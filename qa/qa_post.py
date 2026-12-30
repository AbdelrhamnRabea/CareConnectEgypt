import urllib.request, urllib.parse, urllib.error, http.cookiejar, re, json, sys, sqlite3, os
from datetime import datetime, timedelta
sys.stdout.reconfigure(encoding='utf-8')
BASE = os.environ.get('QA_BASE', 'http://127.0.0.1:5081')
DB = os.environ.get('QA_DB', os.path.join(os.path.dirname(__file__), 'qa.db'))
BAD = []
FUTURE = (datetime.now() + timedelta(days=3)).strftime('%Y-%m-%d')
FUTURE_DT = FUTURE + 'T10:00'

class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, req, fp, code, msg, headers, newurl):
        return None

class Client:
    def __init__(self, label):
        self.label = label
        self.cj = http.cookiejar.CookieJar()
        self.results = []

    def req(self, path, data=None, headers=None):
        body = None
        hd = dict(headers or {})
        if isinstance(data, dict):
            body = urllib.parse.urlencode(data, doseq=True).encode()
            hd.setdefault('Content-Type', 'application/x-www-form-urlencoded')
        elif isinstance(data, (str, bytes)):
            body = data.encode() if isinstance(data, str) else data
        r = urllib.request.Request(BASE + path, data=body, headers=hd)
        op = urllib.request.build_opener(urllib.request.HTTPCookieProcessor(self.cj), NoRedirect())
        try:
            resp = op.open(r, timeout=35)
            status, url, text, loc = resp.status, resp.url, resp.read().decode('utf-8', 'replace'), resp.headers.get('Location')
        except urllib.error.HTTPError as e:
            status, url, text, loc = e.code, e.url, e.read().decode('utf-8', 'replace'), e.headers.get('Location')
        except Exception as e:
            status, url, text, loc = 0, path, str(e), None
        self.results.append((status, path, loc, len(text), text))
        return status, url, text, loc

    def token(self, html):
        m = re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"', html)
        return m.group(1) if m else ''

    def post(self, name, path, form_page, fields, json_body=False):
        fst, _, html, floc = self.req(form_page)
        tok = self.token(html)
        if not tok and not json_body:
            print(f'  [WARN] {self.label} {name}: no antiforgery token on {form_page} (status {fst}, loc {floc})')
        if json_body:
            st, u, text, loc = self.req(path, json.dumps(fields), {'Content-Type': 'application/json'})
        else:
            data = dict(fields)
            if tok:
                data['__RequestVerificationToken'] = tok
            st, u, text, loc = self.req(path, data)
        ok = 200 <= st < 400
        print(f'  [{"OK" if ok else "BAD"}] {self.label} {name}: {st} {path} -> {loc or re.sub(r"\\s+", " ", text[:120])}')
        if not ok:
            BAD.append((self.label, name, path, st))
            print('        ', re.sub(r'\s+', ' ', text[:300]))
        return st, text, loc

    def summary(self):
        bad = [r for r in self.results if r[0] >= 400 or r[0] == 0]
        print(f'== {self.label}: {len(self.results)} requests, {len(bad)} BAD')
        return bad

def db_one(sql, args=()):
    con = sqlite3.connect(DB)
    row = con.execute(sql, args).fetchone()
    con.close()
    return row[0] if row else None

def main():
    # GUEST
    g = Client('GUEST')
    reg = {'FirstName': 'Test', 'LastName': 'Demo', 'Age': '30', 'Gender': 'Male',
           'BloodType': 'Oplus', 'Height': '175', 'Weight': '75', 'IsSmoking': 'false',
           'Email': 'guestqa@careconnect.com', 'Password': 'Guest@123', 'PhoneNumber': '01099998888',
           'SSN': '29912011234567', 'MedicalHistory': 'لا يوجد', 'Governate': 'القاهرة', 'City': 'مدينة نصر',
           'medicinesList': '', 'diseasesList': '', 'HasInsurance': 'false',
           'InsuranceType': '', 'InsuranceCompany': '', 'InsurancePolicyNumber': ''}
    g.post('Register', '/User/Register', '/User/Register', reg)
    g.post('Chat SendMessage', '/Chat/SendMessage', '/Chat/Index',
           {'message': 'ما هي أعراض إنفلونزا الموسم؟'}, json_body=True)
    g.post('Home SubmitBooking', '/Home/SubmitBooking', '/Home/Booking',
           {'Name': 'زائر', 'Doctor': 'د. أحمد', 'Clinic': 'عيادة القلب', 'Governorate': 'القاهرة', 'Condition': 'فحص دوري'})
    g.post('Hospital CheckAvailability', '/Hospital/CheckAvailability', '/Hospital/BookAppointment/1',
           {'HospitalId': 1, 'Specialty': 'Pediatrics', 'AppointmentDate': FUTURE + 'T10:00:00'}, json_body=True)
    g.summary()

    # PATIENT
    p = Client('PATIENT')
    st, _, h, loc = p.req('/User/Login', {'email': 'patient@careconnect.com', 'password': 'Patient@123'})
    print('PATIENT login', st, loc)
    p.post('Clinic BookAppointment', '/Clinic/BookAppointment', '/Clinic/BookAppointment/1',
           {'ClinicId': '1', 'AppointmentDate': FUTURE_DT, 'PatientNotes': 'QA test', 'IsEmergency': 'false',
            'InsuranceCardNumber': '', 'InsuranceType': ''})
    aid = db_one('select max(Id) from Appointments')
    p.post('Clinic CancelAppointment', f'/Clinic/CancelAppointment/{aid}', '/Clinic/MyAppointments', {})
    p.post('Hospital BookAppointment', '/Hospital/BookAppointment', '/Hospital/BookAppointment/1',
           {'HospitalId': '1', 'Specialty': 'Pediatrics', 'AppointmentDate': FUTURE + 'T11:00', 'IsEmergency': 'false', 'PatientNotes': 'QA'})
    hid = db_one('select max(Id) from HospitalAppointments')
    p.post('Hospital CancelAppointment', f'/Hospital/CancelAppointment/{hid}', '/Hospital/MyAppointments', {})
    p.post('Insurance RequestInsurance', '/Insurance/RequestInsurance', '/Insurance/RequestInsurance',
           {'UserName': 'Ahmed Mohamed', 'RequestedMedicines': 'باراسيتامول', 'RequestedSpecialty': 'طب القلب',
            'PreferredGovernate': 'القاهرة', 'PreferredCity': 'مدينة نصر', 'AdditionalNotes': 'طلب تجريبي',
            'UserSSN': '29812011234567', 'UserPhone': '01012345678', 'MedicalHistory': 'لا يوجد'})
    rid = db_one('select max(Id) from InsuranceRequests')
    p.post('Insurance UpdateRequest', '/Insurance/UpdateRequest', f'/Insurance/EditRequest/{rid}',
           {'RequestId': str(rid), 'UserName': 'Ahmed Mohamed', 'RequestedMedicines': 'فيتامين د',
            'RequestedSpecialty': 'طب القلب', 'PreferredGovernate': 'القاهرة', 'PreferredCity': 'مدينة نصر',
            'AdditionalNotes': 'تحديث الطلب'})
    p.post('Forum Create', '/Forum/Create', '/Forum/Create', {'Content': 'ما هي أفضل طريقة للوقاية من نزلات البرد؟'})
    pid = db_one('select max(Id) from ForumPosts')
    p.post('Forum Edit', f'/Forum/Edit/{pid}', f'/Forum/Edit/{pid}',
           {'id': str(pid), 'Content': 'ما هي أفضل طريقة للوقاية من البرد والإنفلونزا؟'})
    p.post('Forum AddComment', '/Forum/AddComment', '/Forum', {'postId': str(pid), 'commentContent': 'شكرًا على السؤال'})
    cid = db_one('select max(Id) from Comments')
    p.post('Forum EditComment', f'/Forum/EditComment/{cid}', f'/Forum/EditComment/{cid}',
           {'id': str(cid), 'Content': 'الوقاية بالغسل والنوم الكافي'})
    p.post('Forum DeleteComment', f'/Forum/DeleteComment/{cid}', '/Forum', {})
    p.post('Forum Delete', f'/Forum/Delete/{pid}', '/Forum', {})
    con = sqlite3.connect(DB)
    con.execute('update Appointments set Status=4 where Id=?', (aid,))
    con.commit(); con.close()
    p.post('Review SubmitReview', '/Review/SubmitReview', f'/Review/SubmitReview/{aid}',
           {'AppointmentId': str(aid), 'Rating': '5', 'Comment': 'خدمة ممتازة'})
    revid = db_one('select max(Id) from Reviews')
    p.post('Review EditReview', f'/Review/EditReview/{revid}', f'/Review/EditReview/{revid}',
           {'AppointmentId': str(aid), 'Rating': '4', 'Comment': 'تجربة جيدة جداً'})
    p.post('Review DeleteReview', f'/Review/DeleteReview/{revid}', '/Clinic/BookAppointment/1', {})
    p.summary()

    # DOCTOR
    d = Client('DOCTOR')
    d.post('Doctor Login', '/Doctor/Login', '/Doctor/Login',
           {'email': 'dr.ahmed@careconnect.com', 'password': 'Doctor@123'})
    apt = db_one('select Id from Appointments where ClinicId in (select Id from Clinics where DoctorId=1) order by Id limit 1')
    d.post('UpdateAppointmentStatus', '/Doctor/UpdateAppointmentStatus', '/Doctor/Appointments',
           {'appointmentId': str(apt), 'status': '2'})
    d.post('ConfirmAppointment', f'/Doctor/ConfirmAppointment/{apt}', '/Doctor/Appointments', {})
    d.post('CompleteAppointment', f'/Doctor/CompleteAppointment/{apt}', '/Doctor/Appointments', {})
    d.post('CancelAppointment', f'/Doctor/CancelAppointment/{apt}', '/Doctor/Appointments', {})
    d.post('UpdateClinicHours', '/Doctor/UpdateClinicHours', '/Doctor/ClinicSettings', {'workingHours': '9am - 5pm'})
    d.post('AddClinic', '/Doctor/AddClinic', '/Doctor/AddClinic',
           {'Name': 'QA Clinic', 'ClinicType': '1', 'Address': 'Test St', 'Governorate': 'القاهرة', 'City': 'مدينة نصر',
            'PhoneNumber': '01011112222', 'ConsultationFees': '250', 'WorkingHours': '9-5'})
    d.post('EditClinic', '/Doctor/EditClinic', '/Doctor/EditClinic/1',
           {'Id': '1', 'Name': 'Clinic - Dr. Ahmed Hassan', 'ClinicType': '1', 'Address': 'Nasr City', 'Governorate': 'القاهرة',
            'City': 'مدينة نصر', 'PhoneNumber': '01011112222', 'ConsultationFees': '300', 'WorkingHours': '9-5'})
    req_id = db_one('select max(Id) from InsuranceRequests')
    d.post('Insurance RespondToRequest', '/Insurance/RespondToRequest', '/Insurance/DoctorDashboard',
           {'requestId': str(req_id), 'doctorId': '1', 'action': 'accept', 'responseMessage': 'موعد مناسب',
            'appointmentDate': FUTURE + 'T12:00', 'fees': '250', 'clinicLocation': 'مدينة نصر'})
    d.post('Doctor Logout', '/Doctor/Logout', '/Doctor/Dashboard', {})
    d.summary()

    # ADMIN
    a = Client('ADMIN')
    st, _, h, loc = a.req('/User/Login', {'email': 'admin@careconnect.com', 'password': 'Admin@123'})
    print('ADMIN login', st, loc)
    a.post('CreateDoctor', '/Admin/CreateDoctor', '/Admin/CreateDoctor',
           {'FullName': 'د. QA تجريبي', 'Email': 'qa.doctor@careconnect.com', 'PhoneNumber': '01000001111',
            'YearsOfExperience': '5', 'Specialty': 'طب القلب', 'ConsultationFees': '200',
            'Governate': 'القاهرة', 'City': 'مدينة نصر', 'ClinicAddress': 'شارع التجربة',
            'WorkType': '1', 'WorkingHours': '9-5', 'Password': 'Doctor@123'})
    newdoc = db_one('select Id from Doctors where Email=\'qa.doctor@careconnect.com\'')
    a.post('EditDoctor', '/Admin/EditDoctor', f'/Admin/EditDoctor/{newdoc}',
           {'Id': str(newdoc), 'FullName': 'د. QA معدّل', 'Email': 'qa.doctor@careconnect.com', 'PhoneNumber': '01000001111',
            'YearsOfExperience': '6', 'Specialty': 'طب القلب', 'ConsultationFees': '220',
            'Governate': 'القاهرة', 'City': 'مدينة نصر', 'ClinicAddress': 'شارع التجربة',
            'WorkType': '1', 'WorkingHours': '9-5', 'IsActive': 'true'})
    a.post('ToggleActiveStatus', '/Admin/ToggleActiveStatus', '/Admin/DoctorsList', {'id': str(newdoc)})
    a.post('DeleteDoctor', '/Admin/DeleteDoctor', '/Admin/DoctorsList', {'id': str(newdoc)})
    a.summary()

    con = sqlite3.connect(DB)
    print('\nDB counts:', {t: con.execute(f'select count(*) from "{t}"').fetchone()[0]
                           for t in ['Users','Doctors','Clinics','Hospitals','Appointments','HospitalAppointments',
                                     'InsuranceRequests','ForumPosts','Comments','Reviews']})
    con.close()
    print('\nTOTAL BAD:', len(BAD), BAD)
    sys.exit(1 if BAD else 0)

if __name__ == '__main__':
    main()
