using System.Collections.Generic;
using MonitoramentoIoTFiware.Models;

namespace MonitoramentoIoTFiware.DAO
{
    /// <summary>
    /// Classe DAO padrao ancestral para todos os CRUDs via API FIWARE
    /// </summary>
    public abstract class PadraoDAO<T> where T : PadraoViewModel
    {
        public abstract void Insert(T model);
        public abstract void Update(T model);
        public abstract void Delete(string id);
        public abstract T Consulta(string id);
        public abstract List<T> Listagem();
    }
}
