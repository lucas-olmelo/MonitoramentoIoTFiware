using System;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MonitoramentoIoTFiware.DAO;

namespace MonitoramentoIoTFiware.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            ViewBag.Logado = HelperControllers.VerificaUserLogado(HttpContext.Session);
            ViewBag.IpServidor = FiwareConfig.IpServidor;
            ViewBag.UsarProxyFesa = FiwareConfig.UsarProxyFesa;
            ViewBag.FiwareService = FiwareConfig.FiwareService;
            ViewBag.UrlOrion = FiwareConfig.UrlOrion;
            ViewBag.UrlIotAgent = FiwareConfig.UrlIotAgent;
            ViewBag.UrlSthComet = FiwareConfig.UrlSthComet;
            return View();
        }

        [HttpPost]
        public IActionResult AtualizarConfiguracao(string ipServidor, bool usarProxyFesa)
        {
            try
            {
                FiwareConfig.AtualizarIp(ipServidor, usarProxyFesa);
                HttpContext.Session.Remove("UltimoAlertaEnviado");
                TempData["MsgConfig"] = $"IP atualizado para {FiwareConfig.IpServidor} com sucesso!";
            }
            catch (Exception erro)
            {
                TempData["ErroConfig"] = erro.Message;
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult AtualizarIpAjax(string ipServidor)
        {
            try
            {
                FiwareConfig.AtualizarIp(ipServidor);
                HttpContext.Session.Remove("UltimoAlertaEnviado");
                return Json(new { erro = false, ip = FiwareConfig.IpServidor, msg = $"IP alterado para {FiwareConfig.IpServidor}." });
            }
            catch (Exception erro)
            {
                return Json(new { erro = true, msg = erro.Message });
            }
        }
    }
}