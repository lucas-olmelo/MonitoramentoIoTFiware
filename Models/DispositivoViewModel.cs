namespace MonitoramentoIoTFiware.Models
{
    public class DispositivoViewModel : PadraoViewModel
    {
        /// <summary>
        /// Nome da Entidade no Orion (ex: urn:ngsi-ld:Lamp:001)
        /// </summary>
        public string EntityName { get; set; }

        /// <summary>
        /// Tipo da Entidade no Orion (ex: Lamp, Dht, RgbLed, Alert)
        /// </summary>
        public string EntityType { get; set; }

        /// <summary>
        /// ApiKey do Service Group (ex: TEF)
        /// </summary>
        public string ApiKey { get; set; } = "TEF";

        /// <summary>
        /// Protocolo UltraLight 2.0
        /// </summary>
        public string Protocol { get; set; } = "PDI-IoTA-UltraLight";

        /// <summary>
        /// Transporte (MQTT)
        /// </summary>
        public string Transport { get; set; } = "MQTT";

        /// <summary>
        /// Atributos no formato simplificado: object_id:name:type; object_id:name:type
        /// Ex: t:temperature:Float; h:humidity:Float
        /// </summary>
        public string AtributosTexto { get; set; }

        /// <summary>
        /// Comandos separados por virgula (ex: on, off)
        /// </summary>
        public string ComandosTexto { get; set; }
    }
}
