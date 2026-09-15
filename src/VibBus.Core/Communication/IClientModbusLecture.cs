using System;
using System.Threading;
using System.Threading.Tasks;
using VibBus.Core.Types;

namespace VibBus.Core.Communication
{
    /// <summary>
    /// Contrat public strictement limité aux opérations Modbus de lecture.
    /// Aucune méthode d'écriture ne doit être ajoutée à cette interface.
    /// </summary>
    public interface IClientModbusLecture : IDisposable
    {
        bool EstConnecte { get; }

        void ConfigurerTimeout(int timeoutMillisecondes);

        Task ConnecterAsync(CancellationToken jetonAnnulation);

        Task DeconnecterAsync();

        Task<bool[]> LireCoilsAsync(byte identifiantUnite, ushort adresseDebut, ushort quantite, CancellationToken jetonAnnulation);

        Task<bool[]> LireEntreesDiscretesAsync(byte identifiantUnite, ushort adresseDebut, ushort quantite, CancellationToken jetonAnnulation);

        Task<ushort[]> LireRegistresMaintienAsync(byte identifiantUnite, ushort adresseDebut, ushort quantite, CancellationToken jetonAnnulation);

        Task<ushort[]> LireRegistresEntreeAsync(byte identifiantUnite, ushort adresseDebut, ushort quantite, CancellationToken jetonAnnulation);
    }
}
