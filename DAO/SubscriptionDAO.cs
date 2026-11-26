using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using MonitoramentoIoTFiware.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace MonitoramentoIoTFiware.DAO
{
    public class SubscriptionDAO : PadraoDAO<SubscriptionViewModel>
    {
        private string BaseUrl => $"{FiwareConfig.UrlOrion}/v2/subscriptions";

        private SubscriptionViewModel MontaModel(JToken token)
        {
            var model = new SubscriptionViewModel
            {
                Id = token["id"]?.ToString(),
                Description = token["description"]?.ToString(),
                Status = token["status"]?.ToString() ?? "active",
                TimesSent = token["notification"]?["timesSent"]?.Value<int>() ?? 0
            };

            var entities = token["subject"]?["entities"] as JArray;
            if (entities != null && entities.Count > 0)
            {
                model.EntityId = entities[0]["id"]?.ToString();
                model.EntityType = entities[0]["type"]?.ToString();
            }

            var attrs = token["subject"]?["condition"]?["attrs"] as JArray;
            if (attrs != null && attrs.Count > 0)
            {
                model.Attributes = string.Join(", ", attrs.Select(a => a.ToString()));
            }

            model.NotificationUrl = token["notification"]?["httpCustom"]?["url"]?.ToString()
                                 ?? token["notification"]?["http"]?["url"]?.ToString()
                                 ?? "http://sth-comet:8666/notify";

            var customAttrs = token["notification"]?["httpCustom"]?["json"]?["contextResponses"]?[0]?["contextElement"]?["attributes"] as JArray;
            if (customAttrs != null && customAttrs.Count > 0)
            {
                model.AttributeType = customAttrs[0]["type"]?.ToString() ?? "Float";
            }

            return model;
        }

        private JObject MontaPayloadSubscription(SubscriptionViewModel model, bool incluirStatus)
        {
            var listaAttrs = (model.Attributes ?? "")
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(a => a.Trim())
                .Where(a => !string.IsNullOrEmpty(a))
                .ToList();

            var templateAttrs = new JArray();
            foreach (var attr in listaAttrs)
            {
                templateAttrs.Add(new JObject
                {
                    ["name"] = attr,
                    ["type"] = string.IsNullOrWhiteSpace(model.AttributeType) ? "Float" : model.AttributeType,
                    ["value"] = "${" + attr + "}"
                });
            }

            // Template httpCustom NGSI-v1 conforme modelo compativel com o STH-Comet
            var payload = new JObject
            {
                ["description"] = model.Description,
                ["subject"] = new JObject
                {
                    ["entities"] = new JArray
                    {
                        new JObject
                        {
                            ["id"] = model.EntityId,
                            ["type"] = model.EntityType
                        }
                    },
                    ["condition"] = new JObject
                    {
                        ["attrs"] = new JArray(listaAttrs)
                    }
                },
                ["notification"] = new JObject
                {
                    ["httpCustom"] = new JObject
                    {
                        ["url"] = string.IsNullOrWhiteSpace(model.NotificationUrl) ? "http://sth-comet:8666/notify" : model.NotificationUrl,
                        ["headers"] = new JObject
                        {
                            ["Content-Type"] = "application/json"
                        },
                        ["method"] = "POST",
                        ["json"] = new JObject
                        {
                            ["contextResponses"] = new JArray
                            {
                                new JObject
                                {
                                    ["contextElement"] = new JObject
                                    {
                                        ["id"] = "${id}",
                                        ["type"] = "${type}",
                                        ["isPattern"] = "false",
                                        ["attributes"] = templateAttrs
                                    },
                                    ["statusCode"] = new JObject
                                    {
                                        ["code"] = "200",
                                        ["reasonPhrase"] = "OK"
                                    }
                                }
                            }
                        }
                    }
                }
            };

            if (incluirStatus && !string.IsNullOrWhiteSpace(model.Status))
            {
                payload["status"] = model.Status;
            }

            return payload;
        }

        public override void Insert(SubscriptionViewModel model)
        {
            var payload = MontaPayloadSubscription(model, incluirStatus: false);
            HelperFiwareDAO.ExecutaRequisicao(BaseUrl, HttpMethod.Post, payload.ToString(Formatting.None));
        }

        public override void Update(SubscriptionViewModel model)
        {
            var payload = MontaPayloadSubscription(model, incluirStatus: true);
            string url = $"{BaseUrl}/{Uri.EscapeDataString(model.Id)}";
            HelperFiwareDAO.ExecutaRequisicao(url, new HttpMethod("PATCH"), payload.ToString(Formatting.None));
        }

        public override void Delete(string id)
        {
            string url = $"{BaseUrl}/{Uri.EscapeDataString(id)}";
            HelperFiwareDAO.ExecutaRequisicao(url, HttpMethod.Delete);
        }

        public override SubscriptionViewModel Consulta(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return null;

            string url = $"{BaseUrl}/{Uri.EscapeDataString(id)}";
            string json = HelperFiwareDAO.ExecutaRequisicao(url, HttpMethod.Get, null, retornarNuloSe404: true);
            if (string.IsNullOrEmpty(json))
                return null;

            return MontaModel(JObject.Parse(json));
        }

        public override List<SubscriptionViewModel> Listagem()
        {
            var lista = new List<SubscriptionViewModel>();
            string json = HelperFiwareDAO.ExecutaRequisicao(BaseUrl, HttpMethod.Get);
            if (string.IsNullOrEmpty(json))
                return lista;

            var array = JArray.Parse(json);
            foreach (var item in array)
            {
                lista.Add(MontaModel(item));
            }
            return lista;
        }
    }
}
