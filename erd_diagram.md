# CareConnect Egypt - Entity Relationship Diagram (Traditional ERD)

```mermaid
graph TD
    %% User Entity and Attributes
    User[User]
    UserId((Id))
    UserFirstName((FirstName))
    UserLastName((LastName))
    UserAge((Age))
    UserGender((Gender))
    UserBloodType((BloodType))
    UserHeight((Height))
    UserWeight((Weight))
    UserEmail((Email))
    UserPhone((PhoneNumber))
    UserPassword((Password))
    UserSSN((SSN))
    UserGovernate((Governate))
    UserCity((City))
    UserMedicalHistory((MedicalHistory))
    UserInsurance((HasInsurance))
    UserCreatedDate((CreatedDate))
    UserIsActive((IsActive))

    %% Doctor Entity and Attributes
    Doctor[Doctor]
    DoctorId((Id))
    DoctorFullName((FullName))
    DoctorSpecialty((Specialty))
    DoctorGovernate((Governate))
    DoctorCity((City))
    DoctorAddress((ClinicAddress))
    DoctorPhone((PhoneNumber))
    DoctorEmail((Email))
    DoctorExperience((YearsOfExperience))
    DoctorFees((ConsultationFees))
    DoctorWorkType((WorkType))
    DoctorHours((WorkingHours))
    DoctorActive((IsActive))

    %% Clinic Entity and Attributes
    Clinic[Clinic]
    ClinicId((Id))
    ClinicName((Name))
    ClinicType((ClinicType))
    ClinicAddress((Address))
    ClinicGovernorate((Governorate))
    ClinicCity((City))
    ClinicPhone((PhoneNumber))
    ClinicFees((ConsultationFees))
    ClinicHours((WorkingHours))
    ClinicRating((AverageRating))
    ClinicReviewCount((ReviewCount))
    ClinicActive((IsActive))

    %% Hospital Entity and Attributes
    Hospital[Hospital]
    HospitalId((Id))
    HospitalName((Name))
    HospitalType((HospitalType))
    HospitalAddress((Address))
    HospitalGovernorate((Governorate))
    HospitalCenter((Center))
    HospitalSpecialties((Specialties))
    HospitalPhone((PhoneNumber))
    HospitalHours((WorkingHours))
    HospitalRating((AverageRating))
    HospitalActive((IsActive))

    %% Appointment Entity and Attributes
    Appointment[Appointment]
    AppointmentId((Id))
    AppointmentDate((AppointmentDate))
    AppointmentStatus((Status))
    AppointmentPatientNotes((PatientNotes))
    AppointmentDoctorNotes((DoctorNotes))
    AppointmentEmergency((IsEmergency))
    AppointmentCreated((CreatedDate))
    AppointmentInsuranceCard((InsuranceCardNumber))

    %% HospitalAppointment Entity and Attributes
    HospitalAppointment[HospitalAppointment]
    HospitalAppId((Id))
    HospitalAppSpecialty((Specialty))
    HospitalAppDate((AppointmentDate))
    HospitalAppNotes((PatientNotes))
    HospitalAppEmergency((IsEmergency))
    HospitalAppStatus((Status))

    %% InsuranceRequest Entity and Attributes
    InsuranceRequest[InsuranceRequest]
    InsuranceId((Id))
    InsuranceName((UserName))
    InsuranceSSN((UserSSN))
    InsuranceMedicines((RequestedMedicines))
    InsuranceSpecialty((RequestedSpecialty))
    InsuranceGovernate((PreferredGovernate))
    InsuranceCity((PreferredCity))
    InsuranceStatus((Status))
    InsuranceRequestDate((RequestDate))
    InsuranceResponseDate((ResponseDate))
    InsuranceFees((Fees))

    %% Review Entity and Attributes
    Review[Review]
    ReviewId((Id))
    ReviewRating((Rating))
    ReviewComment((Comment))
    ReviewDate((ReviewDate))
    ReviewHelpful((IsHelpful))
    ReviewHelpfulCount((HelpfulCount))

    %% ForumPost Entity and Attributes
    ForumPost[ForumPost]
    ForumPostId((Id))
    ForumPostTitle((Title))
    ForumPostContent((Content))
    ForumPostCreated((CreatedAt))
    ForumPostUserName((UserName))
    ForumPostLikes((LikesCount))

    %% Comment Entity and Attributes
    Comment[Comment]
    CommentId((Id))
    CommentUserName((UserName))
    CommentContent((Content))
    CommentCreated((CreatedAt))

    %% PostLike Entity and Attributes
    PostLike[PostLike]
    PostLikeId((Id))

    %% Message Entity and Attributes
    Message[Message]
    MessageId((Id))
    MessageContent((Content))
    MessageSentDate((SentDate))
    MessageIsRead((IsRead))
    MessageType((Type))

    %% Relationships (Diamonds)
    Books{Books}
    Owns{Owns}
    Hosts{Hosts}
    Submits{Submits}
    Writes{Writes}
    Creates{Creates}
    Likes{Likes}
    Sends{Sends}
    Receives{Receives}
    RespondsTo{RespondsTo}
    CanBeReviewed{CanBeReviewed}
    Has{Has}
    BooksHospital{BooksHospital}

    %% Connect User Entity to Attributes
    User --- UserId
    User --- UserFirstName
    User --- UserLastName
    User --- UserAge
    User --- UserGender
    User --- UserBloodType
    User --- UserHeight
    User --- UserWeight
    User --- UserEmail
    User --- UserPhone
    User --- UserPassword
    User --- UserSSN
    User --- UserGovernate
    User --- UserCity
    User --- UserMedicalHistory
    User --- UserInsurance
    User --- UserCreatedDate
    User --- UserIsActive

    %% Connect Doctor Entity to Attributes
    Doctor --- DoctorId
    Doctor --- DoctorFullName
    Doctor --- DoctorSpecialty
    Doctor --- DoctorGovernate
    Doctor --- DoctorCity
    Doctor --- DoctorAddress
    Doctor --- DoctorPhone
    Doctor --- DoctorEmail
    Doctor --- DoctorExperience
    Doctor --- DoctorFees
    Doctor --- DoctorWorkType
    Doctor --- DoctorHours
    Doctor --- DoctorActive

    %% Connect Clinic Entity to Attributes
    Clinic --- ClinicId
    Clinic --- ClinicName
    Clinic --- ClinicType
    Clinic --- ClinicAddress
    Clinic --- ClinicGovernorate
    Clinic --- ClinicCity
    Clinic --- ClinicPhone
    Clinic --- ClinicFees
    Clinic --- ClinicHours
    Clinic --- ClinicRating
    Clinic --- ClinicReviewCount
    Clinic --- ClinicActive

    %% Connect Hospital Entity to Attributes
    Hospital --- HospitalId
    Hospital --- HospitalName
    Hospital --- HospitalType
    Hospital --- HospitalAddress
    Hospital --- HospitalGovernorate
    Hospital --- HospitalCenter
    Hospital --- HospitalSpecialties
    Hospital --- HospitalPhone
    Hospital --- HospitalHours
    Hospital --- HospitalRating
    Hospital --- HospitalActive

    %% Connect Appointment Entity to Attributes
    Appointment --- AppointmentId
    Appointment --- AppointmentDate
    Appointment --- AppointmentStatus
    Appointment --- AppointmentPatientNotes
    Appointment --- AppointmentDoctorNotes
    Appointment --- AppointmentEmergency
    Appointment --- AppointmentCreated
    Appointment --- AppointmentInsuranceCard

    %% Connect HospitalAppointment Entity to Attributes
    HospitalAppointment --- HospitalAppId
    HospitalAppointment --- HospitalAppSpecialty
    HospitalAppointment --- HospitalAppDate
    HospitalAppointment --- HospitalAppNotes
    HospitalAppointment --- HospitalAppEmergency
    HospitalAppointment --- HospitalAppStatus

    %% Connect InsuranceRequest Entity to Attributes
    InsuranceRequest --- InsuranceId
    InsuranceRequest --- InsuranceName
    InsuranceRequest --- InsuranceSSN
    InsuranceRequest --- InsuranceMedicines
    InsuranceRequest --- InsuranceSpecialty
    InsuranceRequest --- InsuranceGovernate
    InsuranceRequest --- InsuranceCity
    InsuranceRequest --- InsuranceStatus
    InsuranceRequest --- InsuranceRequestDate
    InsuranceRequest --- InsuranceResponseDate
    InsuranceRequest --- InsuranceFees

    %% Connect Review Entity to Attributes
    Review --- ReviewId
    Review --- ReviewRating
    Review --- ReviewComment
    Review --- ReviewDate
    Review --- ReviewHelpful
    Review --- ReviewHelpfulCount

    %% Connect ForumPost Entity to Attributes
    ForumPost --- ForumPostId
    ForumPost --- ForumPostTitle
    ForumPost --- ForumPostContent
    ForumPost --- ForumPostCreated
    ForumPost --- ForumPostUserName
    ForumPost --- ForumPostLikes

    %% Connect Comment Entity to Attributes
    Comment --- CommentId
    Comment --- CommentUserName
    Comment --- CommentContent
    Comment --- CommentCreated

    %% Connect PostLike Entity to Attributes
    PostLike --- PostLikeId

    %% Connect Message Entity to Attributes
    Message --- MessageId
    Message --- MessageContent
    Message --- MessageSentDate
    Message --- MessageIsRead
    Message --- MessageType

    %% Entity Relationships
    User --- Books
    
    User --- BooksHospital
    BooksHospital --- HospitalAppointment
    
    User --- Submits
    Submits --- InsuranceRequest
    
    User --- Writes
    Writes --- Review
    
    User --- Creates
    Creates --- ForumPost
    
    User --- Likes
    Likes --- PostLike
    
    User --- Sends
    Sends --- Message
    
    User --- Receives
    Receives --- Message
    
    Doctor --- Owns
    Owns --- Clinic
    
    Doctor --- RespondsTo
    RespondsTo --- InsuranceRequest
    
    Clinic --- Hosts
    Hosts --- Appointment
    
    Hospital --- Hosts
    
    Appointment --- CanBeReviewed
    CanBeReviewed --- Review
    
    ForumPost --- Has
    Has --- Comment
    
    ForumPost --- Receives
    
    PostLike --- Likes

    %% Styling
    classDef entity fill:#ff6b6b,stroke:#333,stroke-width:2px,color:#fff
    classDef attribute fill:#4ecdc4,stroke:#333,stroke-width:1px,color:#000
    classDef relationship fill:#a8e6cf,stroke:#333,stroke-width:2px,color:#000
    
    class User,Doctor,Clinic,Hospital,Appointment,HospitalAppointment,InsuranceRequest,Review,ForumPost,Comment,PostLike,Message entity
    class Books,Owns,Hosts,Submits,Writes,Creates,Likes,Sends,Receives,RespondsTo,CanBeReviewed,Has,BooksHospital relationship
```

## How to Convert to Image:

### Option 1: Mermaid Live Editor
1. Go to https://mermaid.live/
2. Copy the code above (everything between the ```mermaid tags)
3. Paste it into the editor
4. Click "Actions" → "Download SVG" or "Download PNG"

### Option 2: Use Draw.io or Lucidchart
For a more professional traditional ERD, you might want to recreate this in:
- **Draw.io** (free): https://app.diagrams.net/
- **Lucidchart**: https://www.lucidchart.com/
- **ERDPlus**: https://erdplus.com/

### Option 3: VS Code Extension
1. Install "Mermaid Preview" extension in VS Code
2. Open this file
3. Use the preview feature
4. Export as image
