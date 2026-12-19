// Copyright © https://myCSharp.de - all rights reserved

namespace MyCSharp.HttpUserAgentParser;

/// <summary>Reported purpose of a robot. The header cannot verify identity or intent.</summary>
public enum HttpUserAgentRobotCategory : byte
{
    /// <summary>No single documented purpose, including non-robots and custom rules.</summary>
    Unknown,
    /// <summary>Building a web search index.</summary>
    SearchIndexing,
    /// <summary>Collecting data for model training.</summary>
    AiTraining,
    /// <summary>Powering search in an AI assistant.</summary>
    AiSearch,
    /// <summary>Fetching content at a user's request.</summary>
    UserInitiatedRetrieval,
    /// <summary>Generating link previews for social sharing.</summary>
    SocialPreview,
    /// <summary>Analyzing sites for search engine optimization.</summary>
    Seo,
    /// <summary>Monitoring site availability.</summary>
    Monitoring,
    /// <summary>Preserving web content.</summary>
    Archiving
}
