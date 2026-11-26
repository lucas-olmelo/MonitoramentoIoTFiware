using System;
using System.Net;
using System.Net.Http;
using System.Text;

namespace MonitoramentoIoTFiware.DAO
{
    /// <summary>
    /// Classe auxiliar estatica para executar chamadas REST (GET, POST, PUT, PATCH, DELETE)
    /// nas APIs do FIWARE (equivalente ao HelperDAO da Apostila).
    /// </summary>
    public static class HelperFiwareDAO
    {
        public static string ExecutaRequisicao(string url, HttpMethod metodo, string jsonBody = null, bool retornarNuloSe404 = false)
        {
            using (var httpClient = FiwareConfig.GetHttpClient())
            {
                using (var request = new HttpRequestMessage(metodo, url))
                {
                    request.Headers.Add("fiware-service", FiwareConfig.FiwareService);
                    request.Headers.Add("fiware-servicepath", FiwareConfig.FiwareServicePath);

                    if (jsonBody != null)
                    {
                        request.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
                    }

                    using (var response = httpClient.SendAsync(request).Result)
                    {
                        string conteudo = response.Content.ReadAsStringAsync().Result;

                        if (retornarNuloSe404 && response.StatusCode == HttpStatusCode.NotFound)
                            return null;

                        if (!response.IsSuccessStatusCode)
                        {
                            throw new Exception($"Erro na API FIWARE ({metodo} {url}) - HTTP {(int)response.StatusCode} ({response.StatusCode}): {conteudo}");
                        }

                        return conteudo;
                    }
                }
            }
        }
    }
}
