using Soulvail.Core.Ai;
using Soulvail.Core.Content;

namespace Soulvail.Core.Events;

/// <summary>A visible form transition on the existing lead, after the new form is readable.</summary>
public readonly struct HoundFormChanged
{
    public readonly int PetId;
    public readonly ContentId PreviousFormId;
    public readonly ContentId FormId;
    public readonly ApexExitReason ExitReason;

    public HoundFormChanged(int petId, ContentId previousFormId, ContentId formId,
        ApexExitReason exitReason = ApexExitReason.None)
    {
        PetId = petId;
        PreviousFormId = previousFormId;
        FormId = formId;
        ExitReason = exitReason;
    }
}
