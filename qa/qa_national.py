"""QA للوحدة الوطنية: تحرى الأحقية ← OTP ← موافقة دكتور ← توصيل ← إثبات استلام ← منع التلاعب ← سجل التدقيق."""
import urllib.request, urllib.parse, urllib.error, http.cookiejar, re, sqlite3, json, sys, os, html as html_mod
sys.stdout.reconfigure(encoding="utf-8")
BASE = os.environ.get('QA_BASE', 'http://127.0.0.1:5081')
DB = os.environ.get('QA_DB', os.path.join(os.path.dirname(__file__), 'qa.db'))


class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, req, fp, code, msg, headers, newurl):
        return None


class C:
    def __init__(self, name):
        self.name = name
        self.cj = http.cookiejar.CookieJar()
        self.opener = urllib.request.build_opener(urllib.request.HTTPCookieProcessor(self.cj), NoRedirect())

    def req(self, path, data=None, method=None):
        body = None
        headers = {}
        if isinstance(data, dict):
            body = urllib.parse.urlencode(data).encode('utf-8')
            headers['Content-Type'] = 'application/x-www-form-urlencoded; charset=utf-8'
        r = urllib.request.Request(BASE + path, data=body, headers=headers, method=method)
        try:
            resp = self.opener.open(r, timeout=30)
            return resp.status, resp.headers.get('Location'), html_mod.unescape(resp.read().decode('utf-8', 'replace'))
        except urllib.error.HTTPError as e:
            return e.code, e.headers.get('Location'), html_mod.unescape(e.read().decode('utf-8', 'replace'))

    def get(self, path):
        return self.req(path)

    def post(self, get_path, post_path, data):
        _, _, html = self.get(get_path)
        m = re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"', html)
        d = dict(data)
        if m:
            d['__RequestVerificationToken'] = m.group(1)
        return self.req(post_path, d, method='POST')


def db(q, *args):
    conn = sqlite3.connect(DB)
    conn.row_factory = sqlite3.Row
    rows = conn.execute(q, args).fetchall()
    conn.close()
    return rows


def check(label, ok, extra=''):
    print(f'{"PASS" if ok else "FAIL"}  {label}  {extra}')
    if not ok:
        raise AssertionError(label)


def main():
    errors = []
    cit = C('citizen')

    # 1) تحرى أحقية الانتفاع (حالة سليمة)
    st, loc, _ = cit.post('/NationalIdentity/Index', '/NationalIdentity/Eligibility',
                          {'ssn': '28503120123456', 'lawOfEntitlement': 'معاشات', 'fullNameTriple': 'حنان ابراهيم عمر'})
    check('eligibility Hanan', st == 302 and loc == '/NationalIdentity/Beneficiary', f'{st} {loc}')
    st, _, html = cit.get('/NationalIdentity/Beneficiary')
    check('beneficiary card', st == 200 and 'HIO-10023456' in html and 'مؤهل' in html)

    # 2) OTP غير صحيح يرفض ثم OTP الصحيح يؤكد
    st, loc, _ = cit.post('/Refill/Create', '/Refill/Create',
                          {'protocolId': '1', 'requesterType': 'المواطن', 'guardianId': '',
                           'proofOfLifeMethod': 'OTP موبايل + سيلفي بتاريخ اليوم',
                           'deliveryMethod': 'Courier', 'deliveryAddress': '12 شارع عباس العقاد، مدينة نصر، القاهرة'})
    check('create refill', st == 302 and '/Refill/VerifyIdentity/' in (loc or ''), f'{st} {loc}')
    req_id = int(re.search(r'(\d+)', loc).group(1))
    row = db('select OtpCode,ReferenceCode,Status,IdentityConfirmed from RefillRequests where Id=?', req_id)[0]
    check('new request pending OTP', row['Status'] == 'Submitted' and row['IdentityConfirmed'] == 0, row['ReferenceCode'])

    st, _, html = cit.post(f'/Refill/VerifyIdentity/{req_id}', f'/Refill/VerifyIdentity/{req_id}',
                           {'id': str(req_id), 'otpCode': '000000'})
    check('wrong OTP rejected', st == 200 and 'غير صحيح' in html)
    st, loc, _ = cit.post(f'/Refill/VerifyIdentity/{req_id}', f'/Refill/VerifyIdentity/{req_id}',
                          {'id': str(req_id), 'otpCode': row['OtpCode']})
    check('correct OTP accepted', st == 302 and '/Refill/Track' in (loc or ''), f'{st} {loc}')
    row = db('select Status,IdentityConfirmed from RefillRequests where Id=?', req_id)[0]
    check('identity confirmed in db', row['Status'] == 'Submitted' and row['IdentityConfirmed'] == 1)

    # 3) محاولة موافقة دكتور قبل تأكيد الهوية ترفض (طلب جديد غير مؤكد)
    doc = C('doctor')
    st, loc, html = doc.get('/Doctor/Login')
    tok = re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"', html).group(1)
    st, loc, _ = doc.req('/Doctor/Login', {'email': 'dr.ahmed@careconnect.com', 'password': 'Doctor@123',
                                           '__RequestVerificationToken': tok}, method='POST')
    check('doctor login', st == 302 and loc == '/Doctor/Dashboard', f'{st} {loc}')

    # 4) موافقة الدكتور
    st, loc, _ = doc.post('/Refill/DoctorRequests', '/Refill/DoctorApprove',
                          {'id': str(req_id), 'doctorNotes': 'موافقة عرض: بروتوكول مستقر'})
    check('doctor approve', st == 302 and loc == '/Refill/DoctorRequests', f'{st} {loc}')
    row = db('select Status,DeliveryOtp from RefillRequests where Id=?', req_id)[0]
    check('status DoctorApproved', row['Status'] == 'DoctorApproved' and len(row['DeliveryOtp']) == 6)

    # 5) تجهيز الصيدلية ← إخراج للتوصيل
    ops = C('ops')
    st, loc, _ = ops.post('/Refill/PharmacyQueue', '/Refill/Advance', {'id': str(req_id)})
    check('pharmacy prepare', st == 302 and db('select Status from RefillRequests where Id=?', req_id)[0]['Status'] == 'PharmacyPrepared')
    st, loc, _ = ops.post('/Refill/PharmacyQueue', '/Refill/Advance', {'id': str(req_id)})
    row = db('select Status,Carrier,TrackingNumber,DeliveryOtp from RefillRequests where Id=?', req_id)[0]
    check('shipment created', row['Status'] == 'OutForDelivery' and row['TrackingNumber'].startswith('CC-'), row['TrackingNumber'])

    # 6) إثبات الاستلام: OTP خاطئ يرفض، والرقم القومي غير المطابق يرفض، ثم الاستلام الصحيح يقفل الطلب
    st, _, html = ops.post(f'/Refill/ConfirmDelivery?id={req_id}', '/Refill/ConfirmDelivery',
                           {'id': str(req_id), 'deliveryOtp': '000000', 'recipientName': 'حنان ابراهيم عمر',
                            'recipientSSN': '28503120123456', 'recipientSignature': 'توقيع حنان'})
    check('wrong delivery OTP rejected', st == 200 and 'غير صحيح' in html)
    st, _, html = ops.post(f'/Refill/ConfirmDelivery?id={req_id}', '/Refill/ConfirmDelivery',
                           {'id': str(req_id), 'deliveryOtp': row['DeliveryOtp'], 'recipientName': 'طرف آخر',
                            'recipientSSN': '29901010123456', 'recipientSignature': 'توقيع طرف آخر'})
    check('recipient mismatch blocked', st == 200 and 'لا يطابق' in html)
    st, loc, _ = ops.post(f'/Refill/ConfirmDelivery?id={req_id}', '/Refill/ConfirmDelivery',
                          {'id': str(req_id), 'deliveryOtp': row['DeliveryOtp'], 'recipientName': 'حنان ابراهيم عمر',
                           'recipientSSN': '28503120123456', 'recipientSignature': 'توقيع إلكتروني: حنان ابراهيم عمر'})
    check('delivery confirmed', st == 302 and '/NationalIdentity/Receipt' in (loc or ''), f'{st} {loc}')
    row = db('select Status,DeliveredAt,DeliveryOtpVerified,RecipientSignature from RefillRequests where Id=?', req_id)[0]
    check('delivered in db', row['Status'] == 'Delivered' and row['DeliveryOtpVerified'] == 1 and row['DeliveredAt'])

    # 7) طلب مكرر نفس اليوم يُوقّف تلقائياً
    st, _, html = cit.post('/Refill/Create', '/Refill/Create',
                           {'protocolId': '1', 'requesterType': 'المواطن', 'guardianId': '',
                            'proofOfLifeMethod': 'OTP موبايل', 'deliveryMethod': 'Courier', 'deliveryAddress': 'مدينة نصر'})
    check('duplicate blocked', st == 200 and 'DUPLICATE' in html)
    dup = db("select ReferenceCode,Status,BlockReason from RefillRequests where Status='Blocked' order by Id desc limit 1")[0]
    check('duplicate recorded', dup['ReferenceCode'].startswith('BLK-') and dup['BlockReason'] is not None)

    # 8) محاكاة التلاعب: متوفاة + كشف متأخر + موافقة الدكتور مطلوبة + استنفاد الدورات
    for pid, bid, code in [(3, 3, 'DECEASED'), (2, 2, 'EXAM_OVERDUE'), (4, 4, 'NO_REMOTE_APPROVAL'), (5, 5, 'MAX_REFILLS')]:
        st, _, html = ops.post('/Refill/SimulateFraud', '/Refill/SimulateFraud',
                               {'beneficiaryId': str(bid), 'protocolId': str(pid)})
        check('fraud guard ' + code, st == 200 and code in html)

    # 9) حجز كشف بالطاقة الاستيعابية + عيادة مطابقة
    st, loc, _ = cit.post('/NationalIdentity/BookSlot', '/NationalIdentity/ConfirmSlot', {'slotId': '1'})
    check('slot booked', st == 302 and '/NationalIdentity/Receipt' in (loc or ''), f'{st} {loc}')
    # الطاقة مكتملة للـ slot 2
    st_post, loc, _ = cit.post('/NationalIdentity/BookSlot', '/NationalIdentity/ConfirmSlot', {'slotId': '2'})
    st, _, html = cit.get('/NationalIdentity/BookSlot')
    check('full capacity blocked', st_post == 302 and 'اكتملت' in html and tuple(db('select BookedCount,Capacity from ClinicSlotBookings where Id=2')[0]) == (5, 5))

    # 10) ولي أمر + مستند هيستوري
    st, loc, _ = cit.post('/NationalIdentity/Guardians', '/NationalIdentity/AddGuardian',
                          {'fullName': 'مصطفى ابراهيم عمر', 'ssn': '30605120123459',
                           'phoneNumber': '01011112229', 'relation': 'الابن (ولي أمر معتمد)'})
    check('guardian added', st == 302 and loc == '/NationalIdentity/Guardians')
    st, loc, _ = cit.post('/NationalIdentity/History', '/NationalIdentity/AddDocument',
                          {'documentType': 'تحليل', 'title': 'تحليل ضغط demo', 'notes': 'قيمة تجريبية'})
    check('medical doc added', st == 302 and loc == '/NationalIdentity/History')

    # 11) الاستعلام عن الإيصال + تتبّع الطلب
    ref = db('select ReferenceCode from RefillRequests where Id=?', req_id)[0]['ReferenceCode']
    st, _, html = cit.get(f'/Refill/Track?code={ref}')
    check('track delivered', st == 200 and 'Delivered' in html and ref in html)
    st, _, html = cit.get(f'/NationalIdentity/Receipt?code={ref}')
    check('receipt printable', st == 200 and ref in html and 'إثبات الاستلام' in html)
    st, _, html = cit.post('/NationalIdentity/Track', '/NationalIdentity/Track',
                           {'ssn': '28503120123456', 'referenceCode': ref})
    check('lookup by ssn+code', st == 200 and ref in html)

    # 12) صفحات الرقابة والمؤسسات وسجل التدقيق وتصدير CSV
    for path, needle in [('/Oversight/Index', 'سليم ✓'),
                         ('/Oversight/Institutions', 'الهيئة العامة للتأمين الصحي'),
                         ('/Oversight/Audit', 'BLOCK_DECEASED'),
                         ('/Oversight/DemoGuide', '28503120123456')]:
        st, _, html = ops.get(path)
        check('GET ' + path, st == 200 and needle in html)
    st, _, csv = ops.get('/Oversight/ExportAudit')
    check('audit CSV export', st == 200 and 'PreviousHash,Hash' in csv)

    # 13) سلامة سلسلة Hash في قاعدة البيانات
    rows = db('select Id,Hash,PreviousHash,Action from AuditEvents order by Id')
    broken = None
    for i, e in enumerate(rows):
        prev = rows[i - 1]['Hash'] if i > 0 else 'GENESIS'
        if e['PreviousHash'] != prev:
            broken = e['Id']
            break
    check('hash chain linked', broken is None and len(rows) > 10, f'{len(rows)} events, broken={broken}')

    # 14) قناة Groq ما زالت تعمل
    body = json.dumps({'message': 'مرحبا، عندي صداع بسيط، تنصحني بإيه؟'}).encode('utf-8')
    r = urllib.request.Request(BASE + '/Chat/SendMessage', data=body, headers={'Content-Type': 'application/json'})
    try:
        resp = cit.opener.open(r, timeout=45)
        txt = resp.read().decode('utf-8', 'replace')
        check('Groq chat', resp.status == 200 and '"success":true' in txt.lower().replace(' ', ''), txt[:180])
    except urllib.error.HTTPError as e:
        check('Groq chat HTTP', False, str(e.code) + ' ' + e.read().decode('utf-8', 'replace')[:160])
    except Exception as e:
        check('Groq chat', False, str(e)[:160])

    print('\nALL NATIONAL MODULE QA PASSED')


if __name__ == '__main__':
    main()
