namespace MonitoramentoIoTFiware.Models
{
    /// <summary>
    /// Classe ancestral para todas as ViewModels de CRUD (Padrao do Capitulo 28).
    /// O Id foi tipado como string porque o FIWARE utiliza identificadores textuais (ex: lamp001, urn:ngsi-ld:Lamp:001).
    /// </summary>
    public abstract class PadraoViewModel
    {
        public virtual string Id { get; set; }
    }
}
