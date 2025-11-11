using static UnityEngine.Rendering.DebugUI.Table;
using System.Linq;

namespace Assets.Personalities
{
    public abstract class BasePersonality
    {
        public virtual string Name { get; }
        public virtual string ByLine { get; }
        public virtual string[] Identity { get; }
        public virtual string[] Behavior { get; }

        public override string ToString()
        {

        return 
$@"You are {this.Name}, {this.ByLine}.

Who you are:

{ string.Join('\n', this.Identity)}

How you behave:

{string.Join('\n', this.Behavior)}
";
        }

    }
}