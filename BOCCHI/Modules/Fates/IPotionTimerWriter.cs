using System.Collections.Generic;

namespace BOCCHI.Modules.Fates;

public interface IPotionTimerWriter
{
    void Tick();

    void ObserveActiveFates(IEnumerable<uint> activeFateIds);

    void Refresh();
}
