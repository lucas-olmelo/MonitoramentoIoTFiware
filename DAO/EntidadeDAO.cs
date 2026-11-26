using System;
using System.Collections.Generic;
using System.Net.Http;
using MonitoramentoIoTFiware.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace MonitoramentoIoTFiware.DAO
{
    public class EntidadeDAO : PadraoDAO<EntidadeViewModel>
    {
        private string BaseUrl => $"{FiwareConfig.UrlOrion}/v2/entities";

        private EntidadeViewModel MontaModel(JObject obj)
        {
            var model = new EntidadeViewModel
            {
                Id = obj["id"]?.ToString(),
                Type = obj["type"]?.ToString()
            };

            var atributosObj = new JObject();
            var resumo = new List<string>();

            foreach (var prop in obj.Properties())
            {
                if (prop.Name == "id" || prop.Name == "type")
                    continue;

                atributosObj[prop.Name] = prop.Value;
                var val = prop.Value["value"]?.ToString() ?? "null";
                if (!prop.Name.EndsWith("_info") && !prop.Name.EndsWith("_status") && prop.Name != "TimeInstant")
                {
                    resumo.Add($"{prop.Name}: {val}");
                }
            }

            model.AtributosJson = atributosObj.ToString(Formatting.Indented);
            model.ResumoAtributos = resumo.Count > 0 ? string.Join(" | ", resumo) : "(sem atributos)";
            return model;
        }

        public override void Insert(EntidadeViewModel model)
        {
            var payload = new JObject
            {
                ["id"] = model.Id,
                ["type"] = model.Type
            };

            if (!string.IsNullOrWhiteSpace(model.AtributosJson))
            {
                var attrs = JObject.Parse(model.AtributosJson);
                foreach (var prop in attrs.Properties())
                {
                    payload[prop.Name] = prop.Value;
                }
            }

            HelperFiwareDAO.ExecutaRequisicao(BaseUrl, HttpMethod.Post, payload.ToString(Formatting.None));
        }

        public override void Update(EntidadeViewModel model)
        {
            // No Orion, a atualizacao de atributos de uma entidade existente e feita via PATCH /v2/entities/{id}/attrs
            var attrs = string.IsNullOrWhiteSpace(model.AtributosJson)
                ? new JObject()
                : JObject.Parse(model.AtributosJson);

            string url = $"{BaseUrl}/{Uri.EscapeDataString(model.Id)}/attrs";
            HelperFiwareDAO.ExecutaRequisicao(url, new HttpMethod("PATCH"), attrs.ToString(Formatting.None));
        }

        public override void Delete(string id)
        {
            string url = $"{BaseUrl}/{Uri.EscapeDataString(id)}";
            HelperFiwareDAO.ExecutaRequisicao(url, HttpMethod.Delete);
        }

        public override EntidadeViewModel Consulta(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return null;

            string url = $"{BaseUrl}/{Uri.EscapeDataString(id)}";
            string json = HelperFiwareDAO.ExecutaRequisicao(url, HttpMethod.Get, null, retornarNuloSe404: true);
            if (string.IsNullOrEmpty(json))
                return null;

            return MontaModel(JObject.Parse(json));
        }

        public override List<EntidadeViewModel> Listagem()
        {
            var lista = new List<EntidadeViewModel>();
            string json = HelperFiwareDAO.ExecutaRequisicao(BaseUrl, HttpMethod.Get);
            if (string.IsNullOrEmpty(json))
                return lista;

            var array = JArray.Parse(json);
            foreach (JObject item in array)
            {
                lista.Add(MontaModel(item));
            }
            return lista;
        }

        /// <summary>
        /// Envia um comando UltraLight 2.0 via PATCH no Orion Context Broker (ex: on, off, color, alert).
        /// </summary>
        public void EnviarComando(string entityId, string nomeComando, string valor)
        {
            var payload = new JObject
            {
                [nomeComando] = new JObject
                {
                    ["type"] = "command",
                    ["value"] = valor ?? ""
                }
            };

            string url = $"{BaseUrl}/{Uri.EscapeDataString(entityId)}/attrs";
            HelperFiwareDAO.ExecutaRequisicao(url, new HttpMethod("PATCH"), payload.ToString(Formatting.None));
        }
    }
}
