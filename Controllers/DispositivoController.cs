using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using MonitoramentoIoTFiware.DAO;
using MonitoramentoIoTFiware.Models;

namespace MonitoramentoIoTFiware.Controllers
{
    public class DispositivoController : PadraoController<DispositivoViewModel>
    {
        public DispositivoController()
        {
            DAO = new DispositivoDAO();
        }

        protected override void PreencheDadosParaView(string operacao, DispositivoViewModel model)
        {
            base.PreencheDadosParaView(operacao, model);

            if (operacao == "I")
            {
                if (string.IsNullOrEmpty(model.ApiKey)) model.ApiKey = FiwareConfig.ApiKey;
                if (string.IsNullOrEmpty(model.Protocol)) model.Protocol = "PDI-IoTA-UltraLight";
                if (string.IsNullOrEmpty(model.Transport)) model.Transport = "MQTT";
            }

            ViewBag.TiposEntidade = new List<SelectListItem>
            {
                new SelectListItem("Selecione um tipo...", ""),
                new SelectListItem("Lamp (LED + LDR)", "Lamp"),
                new SelectListItem("Dht (DHT11 Temp/Umidade)", "Dht"),
                new SelectListItem("RgbLed (LED RGB)", "RgbLed"),
                new SelectListItem("Alert (LED Azul/RGB + Buzzer)", "Alert"),
                new SelectListItem("Sensor (Generico)", "Sensor")
            };
        }

        protected override void ValidaDados(DispositivoViewModel model, string operacao)
        {
            base.ValidaDados(model, operacao);

            if (operacao == "I" && !string.IsNullOrWhiteSpace(model.Id) && DAO.Consulta(model.Id) != null)
                ModelState.AddModelError("Id", "Já existe um dispositivo com este device_id no IoT Agent!");

            if (string.IsNullOrWhiteSpace(model.EntityName))
                ModelState.AddModelError("EntityName", "Informe o Entity Name (ex: urn:ngsi-ld:Dht:001).");

            if (string.IsNullOrWhiteSpace(model.EntityType))
                ModelState.AddModelError("EntityType", "Selecione o tipo da entidade.");
        }
    }
}
