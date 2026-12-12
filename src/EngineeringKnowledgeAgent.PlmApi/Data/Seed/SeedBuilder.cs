using EngineeringKnowledgeAgent.PlmApi.Domain;

namespace EngineeringKnowledgeAgent.PlmApi.Data.Seed;

/// <summary>
/// Small DSL for building the synthetic catalog. Deterministic by construction:
/// numbers come from per-type counters, dates from a fixed epoch plus day offsets.
/// No randomness and no clock, so every run produces exactly the same data.
/// </summary>
internal sealed class SeedBuilder
{
    private static readonly DateTimeOffset Epoch = new(2024, 1, 8, 0, 0, 0, TimeSpan.Zero);

    private readonly List<Part> _parts = [];
    private readonly List<BomLine> _bomLines = [];
    private readonly List<ChangeRequest> _changeRequests = [];
    private readonly List<Document> _documents = [];
    private readonly Dictionary<PartType, int> _nextNumber = new()
    {
        [PartType.Assembly] = 10001,
        [PartType.Manufactured] = 20001,
        [PartType.Purchased] = 30001,
    };

    public static DateTimeOffset Day(int day) => Epoch.AddDays(day);

    public Part Purchased(string name, string? description = null, string unitOfMeasure = "EA") =>
        Add(PartType.Purchased, name, description, material: null, unitOfMeasure);

    public Part Manufactured(string name, string material, string? description = null) =>
        Add(PartType.Manufactured, name, description, material, "EA");

    /// <summary>Creates an assembly; children get find numbers 10, 20, 30… in the given order.</summary>
    public Part Assembly(string name, string? description, params (Part Child, decimal Quantity)[] children)
    {
        var assembly = Add(PartType.Assembly, name, description, material: null, "EA");
        var findNumber = 10;
        foreach (var (child, quantity) in children)
        {
            _bomLines.Add(new BomLine { Parent = assembly, Child = child, FindNumber = findNumber, Quantity = quantity });
            findNumber += 10;
        }

        return assembly;
    }

    /// <summary>
    /// Gives <paramref name="current"/> history: one obsolete row per entry in
    /// <paramref name="olderRevisions"/> (rev A, B, …), each optionally adjusted to show what
    /// the change was. The current row becomes the next revision, released on <paramref name="releasedOnDay"/>.
    /// </summary>
    public void Supersede(Part current, int releasedOnDay, params Action<Part>[] olderRevisions)
    {
        for (var i = 0; i < olderRevisions.Length; i++)
        {
            var older = Clone(current, RevisionLetter(i), LifecycleState.Obsolete);
            older.CreatedAt = current.CreatedAt.AddDays(i * 90);
            older.ModifiedAt = i + 1 < olderRevisions.Length ? current.CreatedAt.AddDays((i + 1) * 90) : Day(releasedOnDay);
            olderRevisions[i](older);
            _parts.Add(older);
        }

        current.Revision = RevisionLetter(olderRevisions.Length);
        current.CreatedAt = Day(releasedOnDay);
        current.ModifiedAt = Day(releasedOnDay);
    }

    /// <summary>Starts the next revision of a released part (in work, not yet used in any BOM).</summary>
    public Part StartNextRevision(Part released, int day, Action<Part>? change = null)
    {
        var next = Clone(released, RevisionLetter(released.Revision[0] - 'A' + 1), LifecycleState.InWork);
        next.CreatedAt = Day(day);
        next.ModifiedAt = Day(day + 5);
        change?.Invoke(next);
        _parts.Add(next);
        return next;
    }

    public void ChangeRequest(
        string title,
        string description,
        ChangeRequestStatus status,
        ChangeRequestPriority priority,
        string requestedBy,
        int createdOnDay,
        params Part[] affectedParts)
    {
        var isClosed = status is ChangeRequestStatus.Implemented or ChangeRequestStatus.Rejected;
        var changeRequest = new ChangeRequest
        {
            Number = $"CR-{_changeRequests.Count + 1:D6}",
            Title = title,
            Description = description,
            Status = status,
            Priority = priority,
            RequestedBy = requestedBy,
            CreatedAt = Day(createdOnDay),
            ClosedAt = isClosed ? Day(createdOnDay + 21 + (_changeRequests.Count * 5 % 30)) : null,
        };
        foreach (var part in affectedParts)
        {
            changeRequest.AffectedParts.Add(part);
        }

        _changeRequests.Add(changeRequest);
    }

    /// <summary>
    /// Metadata of a released document in <c>corpus/synthetic</c>, linked to the released revision of each part.
    /// Call after the revision history of the parts is complete.
    /// </summary>
    public void Document(
        string number, string revision, DocumentType type, string fileName, string title, params string[] partNumbers)
    {
        var document = new Document
        {
            Number = number,
            Revision = revision,
            Title = title,
            Type = type,
            State = LifecycleState.Released,
            SourcePath = $"synthetic/{fileName}",
            CreatedAt = Day(600 + _documents.Count),
            ModifiedAt = Day(600 + _documents.Count),
        };
        foreach (var partNumber in partNumbers)
        {
            document.Parts.Add(_parts.Single(p => p.Number == partNumber && p.State == LifecycleState.Released));
        }

        _documents.Add(document);
    }

    public PlmSeedData Build() => new(_parts, _bomLines, _changeRequests, _documents);

    private Part Add(PartType type, string name, string? description, string? material, string unitOfMeasure)
    {
        var index = _parts.Count;
        var number = _nextNumber[type]++;
        var prefix = type switch
        {
            PartType.Assembly => "ASM",
            PartType.Manufactured => "MFG",
            _ => "PUR",
        };
        var part = new Part
        {
            Number = $"{prefix}-{number}",
            Revision = "A",
            Name = name,
            Description = description,
            Type = type,
            State = LifecycleState.Released,
            UnitOfMeasure = unitOfMeasure,
            Material = material,
            CreatedAt = Day(index * 7 % 300),
            ModifiedAt = Day((index * 7 % 300) + (index * 11 % 45)),
        };
        _parts.Add(part);
        return part;
    }

    private static Part Clone(Part source, string revision, LifecycleState state) => new()
    {
        Number = source.Number,
        Revision = revision,
        Name = source.Name,
        Description = source.Description,
        Type = source.Type,
        State = state,
        UnitOfMeasure = source.UnitOfMeasure,
        Material = source.Material,
    };

    private static string RevisionLetter(int index) => ((char)('A' + index)).ToString();
}
