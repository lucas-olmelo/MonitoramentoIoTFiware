using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MonitoramentoIoTFiware.DAO;
using MonitoramentoIoTFiware.Models;

namespace MonitoramentoIoTFiware.Controllers
{
    public class DashboardController : Controller
    {
        public IActionResult Index()
        {
            ViewBag.Logado = HelperControllers.VerificaUserLogado(HttpContext.Session);
            return View();
        }

        /// <summary>
        /// Endpoint AJAX que consulta o STH-Comet, calcula as medias na janela definida,
        /// aplica a regra de prioridade (TEMP > HUM > LUM) e envia automaticamente o comando
        /// de alerta (ou NORMAL) ao ESP32 via Orion Context Broker.
        /// </summary>
        public IActionResult ObterDadosDashboard(
            int janelaMedia = 5,
            int lastN = 25,
            double tempMin = 18.0, double tempMax = 30.0,
            double humMin = 30.0, double humMax = 75.0,
            double lumMin = 15.0, double lumMax = 85.0,
            bool controleAutomatico = true)
        {
            try
            {
                var telemetriaDao = new TelemetriaDAO();
                var listTemp = telemetriaDao.ConsultarHistorico("Dht", "urn:ngsi-ld:Dht:001", "temperature", lastN);
                var listHum = telemetriaDao.ConsultarHistorico("Dht", "urn:ngsi-ld:Dht:001", "humidity", lastN);
                var listLum = telemetriaDao.ConsultarHistorico("Lamp", "urn:ngsi-ld:Lamp:001", "luminosity", lastN);

                if (janelaMedia < 1) janelaMedia = 5;

                double? tempAtual = listTemp.Count > 0 ? listTemp.Last().Valor : (double?)null;
                double? humAtual = listHum.Count > 0 ? listHum.Last().Valor : (double?)null;
                double? lumAtual = listLum.Count > 0 ? listLum.Last().Valor : (double?)null;

                double? mediaTemp = listTemp.Count > 0 ? listTemp.TakeLast(janelaMedia).Average(x => x.Valor) : (double?)null;
                double? mediaHum = listHum.Count > 0 ? listHum.TakeLast(janelaMedia).Average(x => x.Valor) : (double?)null;
                double? mediaLum = listLum.Count > 0 ? listLum.TakeLast(janelaMedia).Average(x => x.Valor) : (double?)null;

                // Analise de anomalias com prioridade: 1) TEMP, 2) HUM, 3) LUM, senao NORMAL
                bool anomaliaTemp = mediaTemp.HasValue && (mediaTemp.Value < tempMin || mediaTemp.Value > tempMax);
                bool anomaliaHum = mediaHum.HasValue && (mediaHum.Value < humMin || mediaHum.Value > humMax);
                bool anomaliaLum = mediaLum.HasValue && (mediaLum.Value < lumMin || mediaLum.Value > lumMax);

                string estadoCalculado = "NORMAL";
                string motivo = "Todas as médias estão dentro dos limites de normalidade.";

                if (anomaliaTemp)
                {
                    estadoCalculado = "TEMP";
                    motivo = $"Média de Temperatura ({mediaTemp:F1} °C) fora da faixa [{tempMin} - {tempMax} °C].";
                }
                else if (anomaliaHum)
                {
                    estadoCalculado = "HUM";
                    motivo = $"Média de Umidade ({mediaHum:F1} %) fora da faixa [{humMin} - {humMax} %].";
                }
                else if (anomaliaLum)
                {
                    estadoCalculado = "LUM";
                    motivo = $"Média de Luminosidade ({mediaLum:F1} %) fora da faixa [{lumMin} - {lumMax} %].";
                }

                string avisoComando = "";
                if (controleAutomatico && (tempAtual.HasValue || humAtual.HasValue || lumAtual.HasValue))
                {
                    string ultimoAlerta = HttpContext.Session.GetString("UltimoAlertaEnviado");
                    if (ultimoAlerta != estadoCalculado)
                    {
                        try
                        {
                            var entidadeDao = new EntidadeDAO();
                            entidadeDao.EnviarComando("urn:ngsi-ld:Alert:001", "alert", estadoCalculado);
                            HttpContext.Session.SetString("UltimoAlertaEnviado", estadoCalculado);
                            avisoComando = $"Comando '{estadoCalculado}' enviado automaticamente ao ESP32.";
                        }
                        catch (Exception exCmd)
                        {
                            avisoComando = $"Falha ao disparar alerta ao ESP32: {exCmd.Message}";
                        }
                    }
                }

                return Json(new
                {
                    erro = false,
                    estado = estadoCalculado,
                    motivo = motivo,
                    avisoComando = avisoComando,
                    tempAtual = tempAtual,
                    humAtual = humAtual,
                    lumAtual = lumAtual,
                    mediaTemp = mediaTemp.HasValue ? Math.Round(mediaTemp.Value, 2) : (double?)null,
                    mediaHum = mediaHum.HasValue ? Math.Round(mediaHum.Value, 2) : (double?)null,
                    mediaLum = mediaLum.HasValue ? Math.Round(mediaLum.Value, 2) : (double?)null,
                    historicoTemp = listTemp.Select(x => new { hora = x.DataHora.ToString("HH:mm:ss"), valor = x.Valor }),
                    historicoHum = listHum.Select(x => new { hora = x.DataHora.ToString("HH:mm:ss"), valor = x.Valor }),
                    historicoLum = listLum.Select(x => new { hora = x.DataHora.ToString("HH:mm:ss"), valor = x.Valor })
                });
            }
            catch (Exception erro)
            {
                return Json(new { erro = true, msg = erro.Message });
            }
        }
    }
}
