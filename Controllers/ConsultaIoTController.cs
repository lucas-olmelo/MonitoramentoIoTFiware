using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using MonitoramentoIoTFiware.DAO;
using MonitoramentoIoTFiware.Models;

namespace MonitoramentoIoTFiware.Controllers
{
    public class ConsultaIoTController : Controller
    {
        private void PreparaComboSensores()
        {
            ViewBag.Sensores = new List<SelectListItem>
            {
                new SelectListItem("TODAS AS GRANDEZAS", "TODOS"),
                new SelectListItem("Temperatura (°C) - dht001", "Dht|urn:ngsi-ld:Dht:001|temperature"),
                new SelectListItem("Umidade (%) - dht001", "Dht|urn:ngsi-ld:Dht:001|humidity"),
                new SelectListItem("Luminosidade (%) - lamp001", "Lamp|urn:ngsi-ld:Lamp:001|luminosity")
            };
        }

        public IActionResult ExibeConsultaAvancada()
        {
            try
            {
                ViewBag.Logado = HelperControllers.VerificaUserLogado(HttpContext.Session);
                PreparaComboSensores();
                return View("ConsultaAvancada");
            }
            catch (Exception erro)
            {
                return View("Error", new ErrorViewModel(erro.Message));
            }
        }

        /// <summary>
        /// Action acionada via AJAX (jQuery $.ajax) no padrao do Capitulo 36 da Apostila.
        /// Consome a API do STH-Comet no FIWARE e retorna a PartialView pvGridMensagens.
        /// </summary>
        public IActionResult ObtemDadosConsultaAvancada(string sensor, int lastN, double? valorMin, double? valorMax)
        {
            try
            {
                var dao = new TelemetriaDAO();
                var lista = new List<MensagemIoTViewModel>();

                if (lastN <= 0 || lastN > 100)
                    lastN = 20;

                if (string.IsNullOrEmpty(sensor) || sensor == "TODOS")
                {
                    lista.AddRange(dao.ConsultarHistorico("Dht", "urn:ngsi-ld:Dht:001", "temperature", lastN));
                    lista.AddRange(dao.ConsultarHistorico("Dht", "urn:ngsi-ld:Dht:001", "humidity", lastN));
                    lista.AddRange(dao.ConsultarHistorico("Lamp", "urn:ngsi-ld:Lamp:001", "luminosity", lastN));
                }
                else
                {
                    var partes = sensor.Split('|');
                    if (partes.Length == 3)
                    {
                        lista.AddRange(dao.ConsultarHistorico(partes[0], partes[1], partes[2], lastN));
                    }
                }

                if (valorMin.HasValue)
                    lista = lista.Where(m => m.Valor >= valorMin.Value).ToList();

                if (valorMax.HasValue)
                    lista = lista.Where(m => m.Valor <= valorMax.Value).ToList();

                // Ordena da mensagem mais recente para a mais antiga
                lista = lista.OrderByDescending(m => m.DataHora).ToList();

                return PartialView("pvGridMensagens", lista);
            }
            catch (Exception erro)
            {
                return Json(new { erro = true, msg = erro.Message });
            }
        }
    }
}
