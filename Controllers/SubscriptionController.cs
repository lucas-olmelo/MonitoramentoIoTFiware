using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using MonitoramentoIoTFiware.DAO;
using MonitoramentoIoTFiware.Models;

namespace MonitoramentoIoTFiware.Controllers
{
    public class SubscriptionController : PadraoController<SubscriptionViewModel>
    {
        public SubscriptionController()
        {
            DAO = new SubscriptionDAO();
        }

        protected override void PreencheDadosParaView(string operacao, SubscriptionViewModel model)
        {
            base.PreencheDadosParaView(operacao, model);

            if (operacao == "I")
            {
                if (string.IsNullOrEmpty(model.NotificationUrl))
                    model.NotificationUrl = "http://sth-comet:8666/notify";
                if (string.IsNullOrEmpty(model.Status))
                    model.Status = "active";
            }

            ViewBag.TiposAtributo = new List<SelectListItem>
            {
                new SelectListItem("Float (Temperatura / Umidade)", "Float"),
                new SelectListItem("Integer (Luminosidade)", "Integer"),
                new SelectListItem("Text (Texto)", "Text")
            };

            ViewBag.StatusLista = new List<SelectListItem>
            {
                new SelectListItem("Ativa (active)", "active"),
                new SelectListItem("Inativa (inactive)", "inactive")
            };
        }

        protected override void ValidaDados(SubscriptionViewModel model, string operacao)
        {
            ModelState.Clear();

            // Na inclusao o Orion gera o Id da subscription automaticamente
            if (operacao == "A" && string.IsNullOrWhiteSpace(model.Id))
                ModelState.AddModelError("Id", "Id da Subscription inválido.");

            if (string.IsNullOrWhiteSpace(model.Description))
                ModelState.AddModelError("Description", "Informe uma descrição para a subscription.");

            if (string.IsNullOrWhiteSpace(model.EntityId))
                ModelState.AddModelError("EntityId", "Informe o ID da entidade (ex: urn:ngsi-ld:Dht:001).");

            if (string.IsNullOrWhiteSpace(model.EntityType))
                ModelState.AddModelError("EntityType", "Informe o tipo da entidade (ex: Dht ou Lamp).");

            if (string.IsNullOrWhiteSpace(model.Attributes))
                ModelState.AddModelError("Attributes", "Informe ao menos um atributo separado por vírgula.");
        }
    }
}
