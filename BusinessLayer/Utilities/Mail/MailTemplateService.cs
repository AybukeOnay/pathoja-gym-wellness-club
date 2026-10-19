using BusinessLayer.DTOs.Contact;
using EntityLayer.Concrete;
using System.Net;

namespace BusinessLayer.Utilities.Mail
{
    public static class MailTemplateService
    {
        public static (string Subject, string Body) BuildAdminMail(
            ContactCreateDto dto,
            string? categoryName = null)
        {
            return dto.Type switch
            {
                ContactType.PackageInfoContact => BuildAdminPackageMail(dto, categoryName),
                ContactType.GeneralContact => BuildAdminGeneralMail(dto),
                _ => BuildAdminGeneralMail(dto)
            };
        }

        public static (string Subject, string Body) BuildUserMail(
            ContactCreateDto dto,
            string? categoryName = null)
        {
            return dto.Type switch
            {
                ContactType.PackageInfoContact => BuildUserPackageMail(dto, categoryName),
                ContactType.GeneralContact => BuildUserGeneralMail(dto),
                _ => BuildUserGeneralMail(dto)
            };
        }

        private static (string Subject, string Body) BuildAdminPackageMail(
            ContactCreateDto dto,
            string? categoryName)
        {
            var subject = "Yeni Paket Bilgilendirme Talebi";

            var body = $@"
                <html>
                <body style='font-family: Arial, sans-serif; color:#333; line-height:1.6;'>
                    <h2>Yeni bir paket bilgilendirme talebi oluşturuldu.</h2>

                    <p><strong>Ad Soyad:</strong> {dto.FullName}</p>
                    <p><strong>Telefon:</strong> {dto.Phone}</p>
                    <p><strong>E-posta:</strong> {dto.Email}</p>
                    <p><strong>Kategori:</strong> {categoryName ?? "-"}</p>
                </body>
                </html>";

            return (subject, body);
        }

        private static (string Subject, string Body) BuildAdminGeneralMail(ContactCreateDto dto)
        {
            var subject = "Yeni İletişim Talebi";

            var body = $@"
                <html>
                <body style='font-family: Arial, sans-serif; color:#333; line-height:1.6;'>
                    <h2>Site üzerinden yeni bir iletişim talebi oluşturuldu.</h2>
                    <p><strong>Ad Soyad:</strong> {dto.FullName}</p>
                    <p><strong>Telefon:</strong> {dto.Phone}</p>
                    <p><strong>E-posta:</strong> {dto.Email}</p>
                    <p><strong>Mesaj:</strong><br/>{dto.Message ?? "-"}</p>
                </body>
                </html>";

            return (subject, body);
        }

        // Yeni logo geldiğinde yalnızca bu adresi güncelleyin.
        private const string SignatureLogoUrl = "https://pathoja.com/images/logo_nav_white.png";

        private static (string Subject, string Body) BuildUserPackageMail(
            ContactCreateDto dto,
            string? categoryName)
        {
            var subject = "Pathoja | Bilgi Talebinizi Aldık";

            var body = $@"<!DOCTYPE html>
            <html lang='tr'>
            <head><meta charset='utf-8'><meta name='viewport' content='width=device-width, initial-scale=1.0'></head>
            <body style='margin:0; padding:0; background-color:#f5f3f0; color:#333333; font-family:Arial,sans-serif;'>
                <table role='presentation' width='100%' cellpadding='0' cellspacing='0' border='0' bgcolor='#f5f3f0'>
                    <tr><td align='center' style='padding:24px 12px;'>
                        <table role='presentation' width='100%' cellpadding='0' cellspacing='0' border='0'
                               bgcolor='#ffffff' style='width:100%; max-width:600px; border:1px solid #e8e2dc;'>
                            <tr><td style='padding:28px 24px 20px; border-top:4px solid #b1593f;'>
                                <h1 style='margin:0; font-size:23px; line-height:1.35; font-weight:600; color:#b1593f;'>Bilgi talebinizi aldık</h1>
                            </td></tr>
                            <tr><td style='padding:0 24px 24px; font-size:15px; line-height:1.75;'>
                                <p style='margin:0 0 16px;'>Merhaba {WebUtility.HtmlEncode(dto.FullName)},</p>
                                <p style='margin:0 0 16px;'>Pathoja’ya gösterdiğiniz ilgi için teşekkür ederiz.</p>
                                <p style='margin:0 0 16px;'>Derslerimiz ve paketlerimiz hakkında ilettiğiniz bilgi talebini aldık.
                                Ekibimiz, detayları paylaşmak için bıraktığınız iletişim bilgileri üzerinden sizinle iletişime geçecek.</p>
                                <p style='margin:24px 0 0;'>Görüşmek üzere,<br /><strong>Pathoja Ekibi</strong></p>
                                {BuildSignature()}
                            </td></tr>
                        </table>
                        <table role='presentation' width='100%' cellpadding='0' cellspacing='0' border='0' style='max-width:600px;'>
                            <tr><td style='padding:16px 12px 0; font-size:12px; line-height:1.6; color:#777777;'>
                                Bu e-posta, pathoja.com üzerinden gönderdiğiniz talebi aldığımızı bildirmek için otomatik oluşturulmuştur.
                            </td></tr>
                        </table>
                    </td></tr>
                </table>
            </body></html>";

            return (subject, body);
        }

        private static (string Subject, string Body) BuildUserGeneralMail(ContactCreateDto dto)
        {
            var subject = "Pathoja GYM & Wellness Club - Mesajınız Bize Ulaştı";

            var body = $@"<!DOCTYPE html>
            <html lang='tr'>
            <head><meta charset='utf-8'><meta name='viewport' content='width=device-width, initial-scale=1.0'></head>
            <body style='margin:0; padding:0; background-color:#f5f3f0; color:#000; font-family:Arial,sans-serif;'>
                <table role='presentation' width='100%' cellpadding='0' cellspacing='0' border='0' bgcolor='#f5f3f0'>
                    <tr><td align='center' style='padding:24px 12px;'>
                        <table role='presentation' width='100%' cellpadding='0' cellspacing='0' border='0'
                               bgcolor='#ffffff' style='width:100%; max-width:600px; border:1px solid #e8e2dc;'>
                            <tr><td style='padding:28px 24px 20px; border-top:4px solid #b1593f;'>
                                <h1 style='margin:0; font-size:23px; line-height:1.35; font-weight:600; color:#b1593f;'>Mesajınızı aldık</h1>
                            </td></tr>
                            <tr><td style='padding:0 24px 24px; font-size:15px; line-height:1.75;'>
                                <p style='margin:0 0 16px;'>Merhaba {WebUtility.HtmlEncode(dto.FullName)},</p>
                                <p style='margin:0 0 16px;'>Bizimle iletişime geçtiğiniz için teşekkür ederiz.</p>
                                <p style='margin:0 0 16px;'>Mesajınızı aldık. Ekibimiz, ilettiğiniz konuyu inceleyerek
                                bıraktığınız iletişim bilgileri üzerinden size dönüş yapacak.</p>
                                <p style='margin:24px 0 0;'>Görüşmek üzere,<br /><strong>Pathoja Ekibi</strong></p>
                                {BuildSignature()}
                            </td></tr>
                        </table>
                        <table role='presentation' width='100%' cellpadding='0' cellspacing='0' border='0' style='max-width:600px;'>
                            <tr><td style='padding:16px 12px 0; font-size:12px; line-height:1.6; color:#777777;'>
                                Bu e-posta, pathoja.com üzerinden gönderdiğiniz talebi aldığımızı bildirmek için otomatik oluşturulmuştur.
                            </td></tr>
                        </table>
                    </td></tr>
                </table>
            </body></html>";

            return (subject, body);
        }

        private static string BuildSignature()
        {
            return @"
            <table role='presentation' cellpadding='0' cellspacing='0' border='0'
                   style='width:100%; max-width:520px; margin-top:24px; border-top:1px solid #e5e0db; font-family:Arial,sans-serif;'>
                <tr>
                    <td width='120' valign='top' style='width:120px; padding:20px 16px 0 0;'>
                        <a href='https://pathoja.com/' style='text-decoration:none;'>
                            <img src='https://pathoja.com/images/logo_nav_white.png'
                                 alt='Pathoja' width='104'
                                 style='display:block; width:104px; max-width:100%; height:auto; border:0; background-color:#b1593f;' />
                        </a>
                    </td>
                    <td valign='top' style='padding-top:20px; color:#b1593f; font-size:13px; line-height:1.7;'>
                        <strong style='font-size:17px; color:#b1593f;'>PATHOJA</strong><br />
                        <span style='color:#000;'>GYM &amp; Wellness Club</span><br />
                        <a href='mailto:contact@pathoja.com' style='color:#333333; text-decoration:none;'>contact@pathoja.com</a><br />
                        <a href='https://pathoja.com/' style='color:#802b0d; text-decoration:underline;'>pathoja.com</a><br />
                        <a href='https://www.instagram.com/pathoja_/' style='color:#802b0d; text-decoration:underline;'>Instagram: @pathoja_</a>
                    </td>
                </tr>
            </table>";
        }
    }
}

