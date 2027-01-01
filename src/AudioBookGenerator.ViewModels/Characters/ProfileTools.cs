using AudioBookGenerator.ViewModels.Interfaces;
using AudioBookGenerator.ViewModels.Timeline;

namespace AudioBookGenerator.ViewModels.Characters;

/// <summary>What the parts of a profile share.</summary>
internal sealed record ProfileTools(ICastPage Page, ProjectTimeline Timeline, VoiceTools Voices, IDialogs Dialogs);
