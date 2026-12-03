namespace Bbone.Application;

public sealed record AssistantTurn(string Role, string Text);

/// <summary>What the language model sees: the fixed rules, optional questionnaire context and the recent turns.</summary>
public sealed record AssistantPrompt(string System, IReadOnlyList<AssistantTurn> Turns);

/// <summary>Raw model output. Never returned to clients as-is: HealthAssistantService filters and escalates it.</summary>
public sealed record AssistantDraft(string Reply, string Urgency, bool OutOfScope);

/// <summary>Provider-neutral text generation for the symptom chat (local Ollama today).</summary>
public interface IHealthAssistant
{
    bool Available { get; }

    /// <summary>Shown in the consent step: where the conversation is processed. Must stay truthful per provider.</summary>
    string DataNotice { get; }

    Task<AssistantDraft> ReplyAsync(AssistantPrompt prompt, CancellationToken cancellationToken);

    /// <summary>Loads the model into memory so the first real question is not slowed by a cold start.</summary>
    Task WarmUpAsync(CancellationToken cancellationToken);
}
