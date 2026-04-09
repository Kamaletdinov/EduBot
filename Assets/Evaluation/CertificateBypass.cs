using UnityEngine.Networking;

public class CertificateBypass : CertificateHandler
{
    protected override bool ValidateCertificate(byte[] certificateData)
    {
        return true;
    }
}