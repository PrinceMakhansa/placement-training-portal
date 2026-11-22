using System.Text.Json;
using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Domain.Enums;

namespace PlacementPortal.Api.Data.Seed;

public static class SeedInterviewPromptsCatalog
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private static string Points(params string[] points) =>
        JsonSerializer.Serialize(points, JsonOptions);

    public static IReadOnlyList<Question> GetPrompts()
    {
        return
        [
            // ============ INTERVIEW PREP (10 prompts) ============
            Prompt(
                "Tell me about yourself",
                TopicConstants.InterviewPrep,
                Difficulty.Easy,
                "Walk me through your background and why you are here today.",
                "Opened with a concise introduction", "Connected past experience to this role", "Closed with what you are looking for next"),

            Prompt(
                "Why do you want this role?",
                TopicConstants.InterviewPrep,
                Difficulty.Easy,
                "What draws you to this position and our company specifically?",
                "Referenced the role's actual responsibilities", "Mentioned something specific about the company", "Avoided generic praise"),

            Prompt(
                "Describe a conflict with a teammate",
                TopicConstants.InterviewPrep,
                Difficulty.Medium,
                "Tell me about a time you disagreed with a teammate. How did you resolve it?",
                "Set the context briefly", "Explained your own contribution to the conflict", "Described the resolution steps", "Reflected on what changed afterwards"),

            Prompt(
                "A time you failed",
                TopicConstants.InterviewPrep,
                Difficulty.Medium,
                "Share a mistake you made at work or in a project. What did you learn?",
                "Owned the mistake without blaming others", "Explained the impact honestly", "Described concrete corrective action", "Named the lasting lesson"),

            Prompt(
                "Handling an ambiguous requirement",
                TopicConstants.InterviewPrep,
                Difficulty.Medium,
                "Tell me about a task where the requirements were unclear. How did you move forward?",
                "Asked clarifying questions", "Made and stated reasonable assumptions", "Confirmed alignment with stakeholders", "Delivered despite ambiguity"),

            Prompt(
                "Leading without authority",
                TopicConstants.InterviewPrep,
                Difficulty.Hard,
                "Describe a time you had to influence people who did not report to you.",
                "Identified the stakeholders", "Built trust before asking for help", "Used persuasion rather than pressure", "Achieved a shared outcome"),

            Prompt(
                "Tight deadline with incomplete information",
                TopicConstants.InterviewPrep,
                Difficulty.Hard,
                "Tell me about shipping under a deadline when key details were still missing.",
                "Prioritised the critical path", "Communicated the risk early", "Reduced scope deliberately", "Delivered a usable result"),

            Prompt(
                "Your greatest strength",
                TopicConstants.InterviewPrep,
                Difficulty.Easy,
                "What is your strongest skill, and how have you demonstrated it?",
                "Named one specific strength", "Gave a concrete example", "Connected it to the role"),

            Prompt(
                "Your biggest weakness",
                TopicConstants.InterviewPrep,
                Difficulty.Medium,
                "What is an area you are working to improve?",
                "Chose a genuine, non-trivial area", "Showed self-awareness", "Described an active improvement plan"),

            Prompt(
                "Why should we hire you?",
                TopicConstants.InterviewPrep,
                Difficulty.Easy,
                "Make your case in under two minutes.",
                "Summarised your strongest evidence", "Matched it to the role's needs", "Ended confidently without arrogance"),

            // ============ SYSTEM DESIGN (10 prompts) ============
            Prompt(
                "Design a URL shortener",
                TopicConstants.SystemDesign,
                Difficulty.Medium,
                "Design a service that maps long URLs to short codes. Cover the core components and data model.",
                "Defined functional and non-functional requirements", "Chose a key generation strategy", "Addressed storage and lookup", "Discussed redirects and expiry"),

            Prompt(
                "Design a chat application",
                TopicConstants.SystemDesign,
                Difficulty.Hard,
                "Design a real-time one-to-one messaging system for millions of users.",
                "Chose a transport (WebSocket/long polling)", "Separated presence from message storage", "Addressed ordering and delivery guarantees", "Discussed horizontal scaling"),

            Prompt(
                "Design a news feed",
                TopicConstants.SystemDesign,
                Difficulty.Hard,
                "Design the feed for a social network where users follow other users.",
                "Compared push vs pull fan-out", "Addressed the celebrity problem", "Chose a caching strategy", "Discussed ranking and freshness"),

            Prompt(
                "Design a rate limiter",
                TopicConstants.SystemDesign,
                Difficulty.Medium,
                "Design a rate limiter that can be used by multiple services.",
                "Chose an algorithm (fixed/sliding window/token bucket)", "Identified the shared store", "Handled distributed consistency", "Defined the client-facing response"),

            Prompt(
                "Design a file storage service",
                TopicConstants.SystemDesign,
                Difficulty.Medium,
                "Design a service like Google Drive for uploading, storing and sharing files.",
                "Separated metadata from blob storage", "Handled large uploads and resumability", "Described deduplication", "Addressed access control and sharing"),

            Prompt(
                "Design a ticket booking system",
                TopicConstants.SystemDesign,
                Difficulty.Hard,
                "Design a system for booking seats for a popular concert without overselling.",
                "Modelled seats and reservations", "Prevented double booking", "Handled payment failure and expiry", "Discussed queueing for spikes"),

            Prompt(
                "Design a search autocomplete",
                TopicConstants.SystemDesign,
                Difficulty.Medium,
                "Design the suggestion feature shown as a user types in a search box.",
                "Chose trie or prefix index", "Addressed ranking by popularity", "Handled latency budgets", "Discussed personalisation trade-offs"),

            Prompt(
                "Design a notification system",
                TopicConstants.SystemDesign,
                Difficulty.Medium,
                "Design a multi-channel notification system (email, SMS, push).",
                "Decoupled producers from delivery", "Chose a queue and workers", "Handled retries and deduplication", "Addressed user preferences"),

            Prompt(
                "Design a metrics dashboard backend",
                TopicConstants.SystemDesign,
                Difficulty.Hard,
                "Design a system that ingests events and serves near-real-time dashboards.",
                "Separated ingestion from querying", "Chose a time-series storage approach", "Addressed aggregation and rollups", "Discussed retention and downsampling"),

            Prompt(
                "Design an e-commerce checkout",
                TopicConstants.SystemDesign,
                Difficulty.Medium,
                "Design the checkout flow from cart to confirmed order.",
                "Modelled cart, inventory and order", "Prevented overselling", "Handled idempotent payment retries", "Addressed failure compensation"),

            // ============ DSA TALKING TRACK (10 prompts) ============
            Prompt(
                "Explain hash tables",
                TopicConstants.Dsa,
                Difficulty.Easy,
                "Explain how a hash table works and when you would choose one.",
                "Explained hashing and index mapping", "Addressed collisions", "Discussed load factor and resizing", "Gave a realistic use case"),

            Prompt(
                "Explain binary search",
                TopicConstants.Dsa,
                Difficulty.Easy,
                "Walk through binary search and its preconditions.",
                "Stated the sorted-array precondition", "Explained the narrowing step", "Noted O(log n) complexity", "Mentioned edge cases"),

            Prompt(
                "Arrays vs linked lists",
                TopicConstants.Dsa,
                Difficulty.Easy,
                "When would you use an array instead of a linked list, and vice versa?",
                "Compared access by index", "Compared insertion and deletion costs", "Mentioned memory locality", "Gave concrete examples"),

            Prompt(
                "Explain recursion and its risks",
                TopicConstants.Dsa,
                Difficulty.Medium,
                "Describe recursion and when you would avoid it.",
                "Defined the base and recursive cases", "Explained the call stack", "Mentioned stack overflow risk", "Offered an iterative alternative"),

            Prompt(
                "BFS vs DFS",
                TopicConstants.Dsa,
                Difficulty.Medium,
                "Compare breadth-first and depth-first traversal of a graph.",
                "Explained the queue vs stack difference", "Compared memory usage", "Named a use case for each", "Noted cycle handling"),

            Prompt(
                "Explain dynamic programming",
                TopicConstants.Dsa,
                Difficulty.Medium,
                "What makes a problem a good candidate for dynamic programming?",
                "Identified optimal substructure", "Identified overlapping subproblems", "Explained memoisation vs tabulation", "Gave an example problem"),

            Prompt(
                "Design a data structure for O(1) min",
                TopicConstants.Dsa,
                Difficulty.Hard,
                "Design a stack that returns its minimum element in constant time.",
                "Used an auxiliary min stack", "Explained push and pop updates", "Handled duplicates", "Stated the complexity"),

            Prompt(
                "Detect a cycle in a linked list",
                TopicConstants.Dsa,
                Difficulty.Medium,
                "Explain how to detect a cycle in a singly linked list.",
                "Described the slow/fast pointer approach", "Explained why it terminates", "Discussed edge cases", "Stated time and space complexity"),

            Prompt(
                "Explain heap usage for top-K",
                TopicConstants.Dsa,
                Difficulty.Medium,
                "How would you find the K largest elements in a large stream of numbers?",
                "Chose a min-heap of size K", "Explained the update rule", "Stated O(n log k) complexity", "Mentioned memory advantage"),

            Prompt(
                "Trade-offs in sorting algorithms",
                TopicConstants.Dsa,
                Difficulty.Hard,
                "How do you choose between quicksort, mergesort and heapsort?",
                "Compared average and worst-case complexity", "Discussed stability", "Mentioned memory usage", "Gave a practical recommendation")
        ];
    }

    private static Question Prompt(
        string title,
        string topic,
        string difficulty,
        string statement,
        params string[] points) =>
        new()
        {
            Title = title,
            Type = QuestionType.InterviewPrompt,
            Topic = topic,
            Difficulty = difficulty,
            Statement = statement,
            ExpectedPoints = Points(points),
            Status = QuestionStatus.Approved,
            Source = QuestionSource.Admin
        };
}
