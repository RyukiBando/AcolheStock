using System.Threading.Tasks;

namespace AcolheStock.Services.Interfaces
{
    /// <summary>
    /// Serviço de backup e recuperação do banco de dados local SQLite.
    /// Vital para aplicações locais de ONGs prevenirem perda de dados.
    /// </summary>
    public interface IBackupService
    {
        /// <summary>
        /// Realiza uma cópia de segurança do arquivo SQLite local para o destino indicado.
        /// </summary>
        Task<string> CriarBackupAsync(string pastaDestino);

        /// <summary>
        /// Restaura o banco de dados a partir de um arquivo de backup (.db).
        /// </summary>
        Task RestaurarBackupAsync(string caminhoArquivoBackup);

        /// <summary>
        /// Obtém o caminho atual do banco SQLite em uso.
        /// </summary>
        string ObterCaminhoBancoAtual();
    }
}

