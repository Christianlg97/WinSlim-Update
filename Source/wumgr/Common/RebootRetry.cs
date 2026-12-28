using System;
using System.Collections.Generic;
using System.Linq;

namespace wumgr
{
    // Si la pila de servicio (SSU) de una acumulativa queda pendiente de reinicio, Windows la
    // activa al arrancar, pero descarta la acumulativa con 0x800F0823 hasta que se reinstala.
    static class RebootRetry
    {
        public const uint ServicingStackRequired = 0x800F0823;

        // Lo que ya fallo antes con este codigo no se vuelve a armar: un solo reintento automatico.
        public static List<string> SelectToArm(IEnumerable<MsUpdate> installed, IEnumerable<MsUpdate> history)
        {
            return installed.Where(update => update.UUID.Length > 0 &&
                !history.Any(entry => SameUpdate(entry, update) && NeedsServicingStack(entry)))
                .Select(update => update.UUID).ToList();
        }

        public static List<MsUpdate> SelectToRetry(ICollection<string> armed, IEnumerable<MsUpdate> pending, IEnumerable<MsUpdate> history)
        {
            return pending.Where(update => armed.Contains(update.UUID, StringComparer.OrdinalIgnoreCase) &&
                history.Where(entry => SameUpdate(entry, update)).OrderByDescending(entry => entry.Date)
                    .Take(1).Any(NeedsServicingStack)).ToList();
        }

        private static bool SameUpdate(MsUpdate left, MsUpdate right)
        {
            return string.Equals(left.UUID, right.UUID, StringComparison.OrdinalIgnoreCase);
        }

        private static bool NeedsServicingStack(MsUpdate entry)
        {
            return unchecked((uint)entry.HResult) == ServicingStackRequired;
        }
    }
}
