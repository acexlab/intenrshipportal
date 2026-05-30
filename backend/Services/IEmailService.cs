namespace backend.Services
{
    public interface IEmailService
    {
        void SendOtpEmail(string toEmail, string otp);

        void SendPasswordResetOtpEmail(string toEmail, string otp);

        void SendApplicationSelectedEmail(
            string toEmail,
            string studentName,
            string internshipTitle,
            string company,
            string location,
            DateTime startDate,
            DateTime endDate);

        void SendCertificateEmail(
            string toEmail,
            string studentName,
            string internshipTitle,
            byte[] certificatePdf,
            string fileName);
    }
}
