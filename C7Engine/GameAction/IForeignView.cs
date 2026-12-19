using System.Collections.Generic;
using C7GameData;

namespace C7Engine.GameAction;

public interface IForeignView {
	List<ForeignLeader> Leaders { set; }
}

public record ForeignLeader(Player Player, float XFactor, float YFactor, string Name, bool Selected);
