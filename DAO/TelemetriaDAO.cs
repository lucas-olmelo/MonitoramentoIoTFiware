using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using MonitoramentoIoTFiware.Models;
using Newtonsoft.Json.Linq;

namespace MonitoramentoIoTFiware.DAO
{
    /// <summary>
    /// Classe DAO responsavel por consultar o historico de mensagens IoT na API do STH-Comet (porta 8666).
    /// </summary>
    public class TelemetriaDAO
    {
        public List<MensagemIoTViewModel> ConsultarHistorico(string entityType, string entityId, string atributo, int lastN = 30)
        {
            var lista = new List<MensagemIoTViewModel>();
            if (lastN <= 0) lastN = 20;

            string url = $"{FiwareConfig.UrlSthComet}/STH/v1/contextEntities/type/{Uri.EscapeDataString(entityType)}/id/{Uri.EscapeDataString(entityId)}/attributes/{Uri.EscapeDataString(atributo)}?lastN={lastN}";
            string json = HelperFiwareDAO.ExecutaRequisicao(url, HttpMethod.Get, null, retornarNuloSe404: true);

            if (string.IsNullOrEmpty(json))
                return lista;

            JObject root = JObject.Parse(json);
            var values = root["contextResponses"]?[0]?["contextElement"]?["attributes"]?[0]?["values"] as JArray;
            if (values == null)
                return lista;

            string unidade = ObterUnidade(atributo);

            foreach (var item in values)
            {
                string valStr = item["attrValue"]?.ToString()?.Replace(',', '.') ?? "0";
                string timeStr = item["recvTime"]?.ToString();

                if (double.TryParse(valStr, NumberStyles.Any, CultureInfo.InvariantCulture, out double valor))
                {
                    DateTime dataHora = DateTime.Now;
                    if (!string.IsNullOrEmpty(timeStr) &&
                        DateTime.TryParse(timeStr, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out DateTime dtUtc))
                    {
                        dataHora = dtUtc.ToLocalTime();
                    }

                    lista.Add(new MensagemIoTViewModel
                    {
                        EntityId = entityId,
                        EntityType = entityType,
                        Atributo = atributo,
                        Unidade = unidade,
                        Valor = valor,
                        DataHora = dataHora
                    });
                }
            }

            return lista;
        }

        private string ObterUnidade(string atributo)
        {
            switch (atributo.ToLower())
            {
                case "temperature": return "°C";
                case "humidity": return "%";
                case "luminosity": return "%";
                default: return "";
            }
        }
    }
}
