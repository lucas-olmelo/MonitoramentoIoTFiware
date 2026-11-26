namespace MonitoramentoIoTFiware.Models
{
    public class SubscriptionViewModel : PadraoViewModel
    {
        public string Description { get; set; }
        public string EntityId { get; set; }
        public string EntityType { get; set; }

        /// <summary>
        /// Atributos monitorados separados por virgula (ex: temperature, humidity)
        /// </summary>
        public string Attributes { get; set; }

        /// <summary>
        /// Tipo do atributo para o template NGSI-v1 do STH-Comet (ex: Float ou Integer)
        /// </summary>
        public string AttributeType { get; set; } = "Float";

        public string NotificationUrl { get; set; } = "http://sth-comet:8666/notify";
        public string Status { get; set; } = "active";
        public int TimesSent { get; set; }
    }
}
