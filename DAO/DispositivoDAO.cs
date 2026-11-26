using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using MonitoramentoIoTFiware.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace MonitoramentoIoTFiware.DAO
{
    public class DispositivoDAO : PadraoDAO<DispositivoViewModel>
    {
        private string BaseUrl => $"{FiwareConfig.UrlIotAgent}/iot/devices";

        private JArray ParseAtributos(string atributosTexto)
        {
            var array = new JArray();
            if (string.IsNullOrWhiteSpace(atributosTexto))
                return array;

            var itens = atributosTexto.Split(';', StringSplitOptions.RemoveEmptyEntries);
            foreach (var item in itens)
            {
                var partes = item.Trim().Split(':');
                if (partes.Length >= 3)
                {
                    array.Add(new JObject
                    {
                        ["object_id"] = partes[0].Trim(),
                        ["name"] = partes[1].Trim(),
                        ["type"] = partes[2].Trim()
                    });
                }
            }
            return array;
        }

        private JArray ParseComandos(string comandosTexto)
        {
            var array = new JArray();
            if (string.IsNullOrWhiteSpace(comandosTexto))
                return array;

            var itens = comandosTexto.Split(',', StringSplitOptions.RemoveEmptyEntries);
            foreach (var item in itens)
            {
                string nomeCmd = item.Trim();
                if (!string.IsNullOrEmpty(nomeCmd))
                {
                    array.Add(new JObject
                    {
                        ["name"] = nomeCmd,
                        ["type"] = "command"
                    });
                }
            }
            return array;
        }

        private DispositivoViewModel MontaModel(JToken token)
        {
            var model = new DispositivoViewModel
            {
                Id = token["device_id"]?.ToString(),
                EntityName = token["entity_name"]?.ToString(),
                EntityType = token["entity_type"]?.ToString(),
                ApiKey = token["apikey"]?.ToString() ?? FiwareConfig.ApiKey,
                Protocol = token["protocol"]?.ToString() ?? "PDI-IoTA-UltraLight",
                Transport = token["transport"]?.ToString() ?? "MQTT"
            };

            var attrs = token["attributes"] as JArray;
            if (attrs != null && attrs.Count > 0)
            {
                model.AtributosTexto = string.Join("; ", attrs.Select(a =>
                    $"{a["object_id"]}:{a["name"]}:{a["type"]}"));
            }

            var cmds = token["commands"] as JArray;
            if (cmds != null && cmds.Count > 0)
            {
                model.ComandosTexto = string.Join(", ", cmds.Select(c => c["name"]?.ToString()));
            }

            return model;
        }

        public override void Insert(DispositivoViewModel model)
        {
            var deviceObj = new JObject
            {
                ["device_id"] = model.Id,
                ["entity_name"] = model.EntityName,
                ["entity_type"] = model.EntityType,
                ["apikey"] = string.IsNullOrWhiteSpace(model.ApiKey) ? FiwareConfig.ApiKey : model.ApiKey,
                ["protocol"] = string.IsNullOrWhiteSpace(model.Protocol) ? "PDI-IoTA-UltraLight" : model.Protocol,
                ["transport"] = string.IsNullOrWhiteSpace(model.Transport) ? "MQTT" : model.Transport
            };

            var attrs = ParseAtributos(model.AtributosTexto);
            if (attrs.Count > 0)
                deviceObj["attributes"] = attrs;

            var cmds = ParseComandos(model.ComandosTexto);
            if (cmds.Count > 0)
                deviceObj["commands"] = cmds;

            var payload = new JObject
            {
                ["devices"] = new JArray { deviceObj }
            };

            HelperFiwareDAO.ExecutaRequisicao(BaseUrl, HttpMethod.Post, payload.ToString(Formatting.None));
        }

        public override void Update(DispositivoViewModel model)
        {
            var payload = new JObject
            {
                ["entity_name"] = model.EntityName,
                ["entity_type"] = model.EntityType,
                ["attributes"] = ParseAtributos(model.AtributosTexto),
                ["commands"] = ParseComandos(model.ComandosTexto)
            };

            string url = $"{BaseUrl}/{Uri.EscapeDataString(model.Id)}";
            HelperFiwareDAO.ExecutaRequisicao(url, HttpMethod.Put, payload.ToString(Formatting.None));
        }

        public override void Delete(string id)
        {
            string url = $"{BaseUrl}/{Uri.EscapeDataString(id)}";
            HelperFiwareDAO.ExecutaRequisicao(url, HttpMethod.Delete);
        }

        public override DispositivoViewModel Consulta(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return null;

            string url = $"{BaseUrl}/{Uri.EscapeDataString(id)}";
            string json = HelperFiwareDAO.ExecutaRequisicao(url, HttpMethod.Get, null, retornarNuloSe404: true);
            if (string.IsNullOrEmpty(json))
                return null;

            JObject obj = JObject.Parse(json);
            return MontaModel(obj);
        }

        public override List<DispositivoViewModel> Listagem()
        {
            var lista = new List<DispositivoViewModel>();
            string json = HelperFiwareDAO.ExecutaRequisicao(BaseUrl, HttpMethod.Get);
            if (string.IsNullOrEmpty(json))
                return lista;

            JObject obj = JObject.Parse(json);
            var devices = obj["devices"] as JArray;
            if (devices != null)
            {
                foreach (var item in devices)
                {
                    lista.Add(MontaModel(item));
                }
            }
            return lista;
        }
    }
}
