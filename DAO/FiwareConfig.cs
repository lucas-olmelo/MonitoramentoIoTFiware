using System;
using System.Net;
using System.Net.Http;
using Microsoft.Extensions.Configuration;

namespace MonitoramentoIoTFiware.DAO
{
    /// <summary>
    /// Classe estatica de configuracao e fabrica de conexoes HTTP com o FIWARE
    /// </summary>
    public static class FiwareConfig
    {
        public static string IpServidor { get; set; } = "";
        public static int PortaOrion { get; set; } = 1026;
        public static int PortaIotAgent { get; set; } = 4041;
        public static int PortaSthComet { get; set; } = 8666;
        public static string FiwareService { get; set; } = "smart";
        public static string FiwareServicePath { get; set; } = "/";
        public static string ApiKey { get; set; } = "TEF";
        public static bool UsarProxyFesa { get; set; } = false;
        public static string EnderecoProxy { get; set; } = "http://proxycefsa.cefsa.corp.local:8080";

        public static string UrlOrion => $"http://{IpServidor}:{PortaOrion}";
        public static string UrlIotAgent => $"http://{IpServidor}:{PortaIotAgent}";
        public static string UrlSthComet => $"http://{IpServidor}:{PortaSthComet}";

        public static void CarregarConfiguracoes(IConfiguration configuration)
        {
            var section = configuration.GetSection("Fiware");
            if (section == null) return;

            if (!string.IsNullOrEmpty(section["IpServidor"]))
                IpServidor = section["IpServidor"];
            if (int.TryParse(section["PortaOrion"], out int pOrion))
                PortaOrion = pOrion;
            if (int.TryParse(section["PortaIotAgent"], out int pIot))
                PortaIotAgent = pIot;
            if (int.TryParse(section["PortaSthComet"], out int pSth))
                PortaSthComet = pSth;
            if (!string.IsNullOrEmpty(section["FiwareService"]))
                FiwareService = section["FiwareService"];
            if (!string.IsNullOrEmpty(section["FiwareServicePath"]))
                FiwareServicePath = section["FiwareServicePath"];
            if (!string.IsNullOrEmpty(section["ApiKey"]))
                ApiKey = section["ApiKey"];
            if (bool.TryParse(section["UsarProxyFesa"], out bool usarProxy))
                UsarProxyFesa = usarProxy;
            if (!string.IsNullOrEmpty(section["EnderecoProxy"]))
                EnderecoProxy = section["EnderecoProxy"];
        }

        /// <summary>
        /// Cria um HttpClient configurado
        /// </summary>
        public static HttpClient GetHttpClient()
        {
            var handler = new HttpClientHandler();

            if (UsarProxyFesa)
            {
                handler.Proxy = new WebProxy
                {
                    Address = new Uri(EnderecoProxy),
                    BypassProxyOnLocal = true,
                    UseDefaultCredentials = true
                };
                handler.UseProxy = true;
            }

            var client = new HttpClient(handler);
            client.Timeout = TimeSpan.FromSeconds(10);
            return client;
        }

        public static void AtualizarIp(string novoIp, bool? usarProxy = null)
        {
            if (string.IsNullOrWhiteSpace(novoIp))
                throw new ArgumentException("O IP da instância EC2 não pode ficar em branco.");

            // Remove espaços, prefixos http:// ou https:// e barras acidentais
            string ipLimpo = novoIp.Trim()
                .Replace("http://", "", StringComparison.OrdinalIgnoreCase)
                .Replace("https://", "", StringComparison.OrdinalIgnoreCase)
                .TrimEnd('/');

            // Se o usuário colou com porta (ex: 52.87.253.232:1026), mantém só o host/IP
            if (ipLimpo.Contains(":"))
                ipLimpo = ipLimpo.Split(':')[0];

            IpServidor = ipLimpo;

            if (usarProxy.HasValue)
                UsarProxyFesa = usarProxy.Value;
        }
    }
}
