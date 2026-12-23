using System.Runtime.CompilerServices;

// The parts-file readers and placement rules of the world tools are internal; their tests read them.
[assembly: InternalsVisibleTo("Tests.EditMode")]
