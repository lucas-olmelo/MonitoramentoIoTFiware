namespace MonitoramentoIoTFiware.Models
{
    public class EntidadeViewModel : PadraoViewModel
    {
        public string Type { get; set; }

        /// <summary>
        /// Representacao JSON dos atributos da entidade no Orion
        /// </summary>
        public string AtributosJson { get; set; }

        /// <summary>
        /// Resumo legivel dos valores atuais para exibicao na listagem
        /// </summary>
        public string ResumoAtributos { get; set; }
    }
}
