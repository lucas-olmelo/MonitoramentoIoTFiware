using System;

namespace MonitoramentoIoTFiware.Models
{
    public class MensagemIoTViewModel
    {
        public string EntityId { get; set; }
        public string EntityType { get; set; }
        public string Atributo { get; set; }
        public string Unidade { get; set; }
        public double Valor { get; set; }
        public DateTime DataHora { get; set; }
    }
}
