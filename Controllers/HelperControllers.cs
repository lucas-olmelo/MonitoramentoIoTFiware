using Microsoft.AspNetCore.Http;

namespace MonitoramentoIoTFiware.Controllers
{
    public class HelperControllers
    {
        public static bool VerificaUserLogado(ISession session)
        {
            string logado = session.GetString("Logado");
            if (logado == null)
                return false;
            else
                return true;
        }
    }
}
