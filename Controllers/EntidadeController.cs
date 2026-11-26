using System;
using Microsoft.AspNetCore.Mvc;
using MonitoramentoIoTFiware.DAO;
using MonitoramentoIoTFiware.Models;
using Newtonsoft.Json.Linq;

namespace MonitoramentoIoTFiware.Controllers
{
    public class EntidadeController : PadraoController<EntidadeViewModel>
    {
        public EntidadeController()
        {
            DAO = new EntidadeDAO();
        }

        protected override void PreencheDadosParaView(string operacao, EntidadeViewModel model)
        {
            base.PreencheDadosParaView(operacao, model);
            if (operacao == "I" && string.IsNullOrWhiteSpace(model.AtributosJson))
            {
                model.AtributosJson = "{\"luminosity\": {\"type\": \"Integer\",\"value\": 0}}";
            }
        }

        protected override void ValidaDados(EntidadeViewModel model, string operacao)
        {
            base.ValidaDados(model, operacao);

            if (operacao == "I" && !string.IsNullOrWhiteSpace(model.Id) && DAO.Consulta(model.Id) != null)
                ModelState.AddModelError("Id", "Entidade já existe no Orion Context Broker!");

            if (string.IsNullOrWhiteSpace(model.Type))
                ModelState.AddModelError("Type", "Informe o tipo da entidade (ex: Lamp, Dht, Alert).");

            if (!string.IsNullOrWhiteSpace(model.AtributosJson))
            {
                try
                {
                    JObject.Parse(model.AtributosJson);
                }
                catch (Exception)
                {
                    ModelState.AddModelError("AtributosJson", "JSON de atributos inválido! Verifique a sintaxe.");
                }
            }
        }

        /// <summary>
        /// Action AJAX para enviar comandos diretamente a uma entidade no Orion (ex: on, off, color, alert).
        /// </summary>
        [HttpPost]
        public IActionResult EnviarComandoAjax(string entityId, string comando, string valor)
        {
            try
            {
                var dao = new EntidadeDAO();
                dao.EnviarComando(entityId, comando, valor);
                return Json(new { erro = false, msg = $"Comando '{comando}' ({valor}) enviado para {entityId} com sucesso!" });
            }
            catch (Exception erro)
            {
                return Json(new { erro = true, msg = erro.Message });
            }
        }
    }
}
