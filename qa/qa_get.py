import urllib.request, urllib.parse, urllib.error, http.cookiejar, re, json, sys, time, os
sys.stdout.reconfigure(encoding='utf-8')
BASE = os.environ.get('QA_BASE', 'http://127.0.0.1:5081')

class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, req, fp, code, msg, headers, newurl):
        return None

class Client:
    def __init__(self, label):
        self.label = label
        self.cj = http.cookiejar.CookieJar()
        self.op = urllib.request.build_opener(urllib.request.HTTPCookieProcessor(self.cj), NoRedirect())
        self.results = []

    def req(self, path, data=None, headers=None, method=None, follow=True):
        body = None
        hd = dict(headers or {})
        if isinstance(data, dict):
            body = urllib.parse.urlencode(data, doseq=True).encode()
            hd.setdefault('Content-Type', 'application/x-www-form-urlencoded')
        elif isinstance(data, str):
            body = data.encode()
        elif isinstance(data, bytes):
            body = data
        r = urllib.request.Request(BASE + path, data=body, headers=hd, method=method)
        op = urllib.request.build_opener(urllib.request.HTTPCookieProcessor(self.cj), NoRedirect()) if not follow else self.op
        # use same cookie jar
        try:
            resp = op.open(r, timeout=25)
            status, url, text, loc = resp.status, resp.url, resp.read().decode('utf-8', 'replace'), resp.headers.get('Location')
        except urllib.error.HTTPError as e:
            status, url, text, loc = e.code, e.url, e.read().decode('utf-8', 'replace'), e.headers.get('Location')
        except Exception as e:
            status, url, text, loc = 0, path, str(e), None
        self.results.append((status, path, loc, len(text)))
        return status, url, text, loc

    def token(self, html):
        m = re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"', html)
        return m.group(1) if m else ''

    def report(self, title):
        # /User/Login is POST-only; GET 405 is intentional
        bad = [r for r in self.results
               if (r[0] >= 400 or r[0] == 0) and not (r[0] == 405 and r[1] == '/User/Login')]
        redir = [r for r in self.results if r[0] in (301, 302)]
        print(f'\n=== {self.label} / {title}: {len(self.results)} requests, {len(bad)} bad, {len(redir)} redirects')
        for st, path, loc, ln in bad:
            print(f'  BAD {st} {path} -> {loc} ({ln} bytes)')
        return bad

def get_routes():
    return [
        '/', '/Home/Index', '/Home/About', '/Home/Booking', '/Home/PrivateClinics',
        '/Home/PublicClinics', '/Home/HospitalsMap', '/Home/Hospitals', '/Home/Privacy',
        '/Home/Chat', '/Home/FirstAid', '/Home/Error',
        '/User/Register', '/User/Login',
        '/Doctor/Login',
        '/Clinic/AllClinics', '/Clinic/PrivateClinics', '/Clinic/GovernmentalClinics',
        '/Hospital/Index', '/Hospital/GetCentersForGovernorate?governorate=Menoufia',
        '/Insurance/RequestInsurance',
        '/Forum', '/Review/ClinicReviews/1',
        '/Chat/Index', '/Chat/Test', '/Chat/TestAPI',
        '/Clinic/GetCitiesForGovernorate?governorate=Cairo',
    ]

def main():
    t0 = time.time()
    # 1. Guest
    g = Client('GUEST')
    for p in get_routes():
        g.req(p)
    g.report('public GETs')

    # 2. Patient
    p = Client('PATIENT')
    st, u, h, loc = p.req('/User/Login', {'email': 'patient@careconnect.com', 'password': 'Patient@123'})
    print('patient login:', st, loc)
    patient_gets = [
        '/Home/Index', '/User/GetCurrentUserInfo',
        '/Clinic/AllClinics', '/Clinic/PrivateClinics', '/Clinic/GovernmentalClinics',
        '/Clinic/BookAppointment/1', '/Clinic/MyAppointments',
        '/Clinic/GetAvailableTimeSlots?clinicId=1&date=2026-12-30',
        '/Clinic/GetUpcomingAppointmentsCount', '/Clinic/GetAppointmentReminders',
        '/Hospital/Index', '/Hospital/BookAppointment/1', '/Hospital/MyAppointments',
        '/Hospital/GetCentersForGovernorate?governorate=Menoufia',
        '/Insurance/RequestInsurance', '/Insurance/MyRequests', '/Insurance/EditRequest/1',
        '/Insurance/RequestDetails/1', '/Insurance/GetUnreadRequestsCount',
        '/Insurance/GetPendingRequestsCount', '/Insurance/GetAllRequests',
        '/Insurance/DoctorDashboard',
        '/Review/SubmitReview/1', '/Review/ClinicReviews/1', '/Review/EditReview/1',
        '/Forum', '/Forum/Create', '/Forum/Edit/1',
        '/Chat/Index', '/Home/FirstAid', '/Home/Calculate',
        '/Admin/Index', '/Admin/DoctorsList', '/Admin/CreateDoctor', '/Admin/GetInsuranceDoctors',
        '/Doctor/Dashboard', '/Doctor/Appointments', '/Doctor/ManageClinics',
    ]
    for r in patient_gets:
        p.req(r)
    p.report('patient GETs')

    # 3. Doctor
    d = Client('DOCTOR')
    _, _, login_html, _ = d.req('/Doctor/Login')
    tok = d.token(login_html)
    st, u, h, loc = d.req('/Doctor/Login', {'email': 'dr.ahmed@careconnect.com', 'password': 'Doctor@123', '__RequestVerificationToken': tok})
    print('doctor login:', st, loc)
    doctor_gets = [
        '/Doctor/Dashboard', '/Doctor/Profile', '/Doctor/Appointments',
        '/Doctor/ClinicSettings', '/Doctor/ManageClinics', '/Doctor/AddClinic',
        '/Doctor/EditClinic/1', '/Doctor/ClinicAppointments/1', '/Doctor/Settings',
        '/Doctor/Patients', '/Doctor/Reports',
        '/Insurance/DoctorDashboard', '/Insurance/MyRequests',
        '/Insurance/GetUnreadRequestsCount', '/Insurance/GetPendingRequestsCount',
        '/Insurance/GetAllRequests', '/Insurance/RequestDetails/1',
        '/Clinic/AllClinics', '/Hospital/Index', '/Forum', '/Chat/Index',
        '/Admin/Index',
    ]
    for r in doctor_gets:
        d.req(r)
    d.report('doctor GETs')

    # 4. Admin
    a = Client('ADMIN')
    st, u, h, loc = a.req('/User/Login', {'email': 'admin@careconnect.com', 'password': 'Admin@123'})
    print('admin login:', st, loc)
    admin_gets = [
        '/Admin/Index', '/Admin/DoctorsList', '/Admin/CreateDoctor',
        '/Admin/EditDoctor/1', '/Admin/DoctorDetails/1', '/Admin/GetInsuranceDoctors',
        '/Insurance/DoctorDashboard', '/Insurance/MyRequests', '/Insurance/GetAllRequests',
        '/Insurance/GetPendingRequestsCount', '/Insurance/GetUnreadRequestsCount',
        '/Clinic/AllClinics', '/Hospital/Index', '/Forum', '/Chat/Index',
        '/Doctor/Dashboard', '/Doctor/ManageClinics',
    ]
    for r in admin_gets:
        a.req(r)
    a.report('admin GETs')

    print('\nElapsed', round(time.time() - t0, 1), 's')

if __name__ == '__main__':
    main()
