using System.Text.Json;
using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Domain.Enums;

namespace PlacementPortal.Api.Data.Seed;

public static class SeedQuestionsCatalog
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private static string McqOptions(params string[] options) =>
        JsonSerializer.Serialize(options, JsonOptions);

    private static string CodingTestCases(params (string Input, string ExpectedOutput, bool IsSample)[] testCases) =>
        JsonSerializer.Serialize(testCases.Select(tc => new
        {
            input = tc.Input,
            expectedOutput = tc.ExpectedOutput,
            isSample = tc.IsSample
        }), JsonOptions);

    private static string ChecklistPoints(params string[] points) =>
        JsonSerializer.Serialize(points, JsonOptions);

    public static IReadOnlyList<Question> GetQuestions()
    {
        return
        [
            // ==========================================
            // 1. QUANTITATIVE APTITUDE (6 MCQs)
            // ==========================================
            new Question
            {
                Title = "Profit & Loss: Successive Discounts",
                Type = QuestionType.Mcq,
                Topic = "quantitative",
                Difficulty = Difficulty.Easy,
                Statement = "An article with a marked price of $1,000 is sold after two successive discounts of 20% and 10%. What is the final selling price?",
                Options = McqOptions("$700", "$720", "$750", "$800"),
                CorrectOptionIndex = 1,
                Explanation = "The first 20% discount reduces the price to $1,000 * 0.80 = $800. The second 10% discount reduces it further to $800 * 0.90 = $720."
            },
            new Question
            {
                Title = "Time & Work: Combined Pipe Efficiency",
                Type = QuestionType.Mcq,
                Topic = "quantitative",
                Difficulty = Difficulty.Medium,
                Statement = "Pipe A can fill a tank in 12 hours, while Pipe B can fill it in 18 hours. If both pipes are opened simultaneously, how many hours will it take to fill the tank completely?",
                Options = McqOptions("6 hours", "7.2 hours", "7.5 hours", "8 hours"),
                CorrectOptionIndex = 1,
                Explanation = "In one hour, Pipe A fills 1/12 and Pipe B fills 1/18 of the tank. Combined hourly rate = 1/12 + 1/18 = 5/36. Total time required = 36/5 = 7.2 hours."
            },
            new Question
            {
                Title = "Speed & Distance: Opposite Trains Crossing",
                Type = QuestionType.Mcq,
                Topic = "quantitative",
                Difficulty = Difficulty.Medium,
                Statement = "Two trains of lengths 140 m and 160 m run on parallel tracks towards each other with speeds of 60 km/h and 48 km/h respectively. In how many seconds will they clear each other from the moment they meet?",
                Options = McqOptions("8 seconds", "10 seconds", "12 seconds", "15 seconds"),
                CorrectOptionIndex = 1,
                Explanation = "Total distance to clear = 140 m + 160 m = 300 m. Relative speed in opposite directions = 60 + 48 = 108 km/h = 108 * (5/18) = 30 m/s. Time = 300 / 30 = 10 seconds."
            },
            new Question
            {
                Title = "Percentages: Successive Salary Adjustment",
                Type = QuestionType.Mcq,
                Topic = "quantitative",
                Difficulty = Difficulty.Easy,
                Statement = "The salary of an employee was increased by 20% and subsequently decreased by 20%. What is the net percentage change in salary?",
                Options = McqOptions("No change", "2% decrease", "4% decrease", "4% increase"),
                CorrectOptionIndex = 2,
                Explanation = "Net percentage change = +20 - 20 + ((20 * -20) / 100) = -4%. The salary decreases by 4%."
            },
            new Question
            {
                Title = "Probability: Drawing Marbles Without Replacement",
                Type = QuestionType.Mcq,
                Topic = "quantitative",
                Difficulty = Difficulty.Medium,
                Statement = "A bag contains 5 red balls, 4 green balls, and 3 blue balls. If two balls are drawn at random without replacement, what is the probability that both are green?",
                Options = McqOptions("1/11", "2/33", "1/9", "4/33"),
                CorrectOptionIndex = 0,
                Explanation = "Total balls = 12. Probability of first green = 4/12 = 1/3. Probability of second green = 3/11. Combined probability = (1/3) * (3/11) = 1/11."
            },
            new Question
            {
                Title = "Compound Interest: Two-Year SI vs CI Difference",
                Type = QuestionType.Mcq,
                Topic = "quantitative",
                Difficulty = Difficulty.Hard,
                Statement = "The difference between simple interest and compound interest (compounded annually) on a certain principal at 10% per annum for 2 years is $65. What is the principal amount?",
                Options = McqOptions("$6,000", "$6,500", "$7,000", "$7,500"),
                CorrectOptionIndex = 1,
                Explanation = "For 2 years, CI - SI = P * (R/100)^2. Here, 65 = P * (10/100)^2 = P * (1/100), leading to P = $6,500."
            },

            // ==========================================
            // 2. LOGICAL REASONING (6 MCQs)
            // ==========================================
            new Question
            {
                Title = "Syllogism: Categorical Deductions",
                Type = QuestionType.Mcq,
                Topic = "logical-reasoning",
                Difficulty = Difficulty.Medium,
                Statement = "Statements:\n1. All roses are flowers.\n2. Some flowers fade quickly.\n\nConclusions:\nI. Some roses fade quickly.\nII. Some flowers are roses.\n\nWhich conclusions logically follow?",
                Options = McqOptions("Only conclusion I follows", "Only conclusion II follows", "Both conclusions I and II follow", "Neither conclusion follows"),
                CorrectOptionIndex = 1,
                Explanation = "Since all roses are flowers, the converse 'Some flowers are roses' is unconditionally true (Conclusion II). Conclusion I cannot be guaranteed because the flowers that fade quickly might not include roses."
            },
            new Question
            {
                Title = "Blood Relations: Mother's Only Son",
                Type = QuestionType.Mcq,
                Topic = "logical-reasoning",
                Difficulty = Difficulty.Easy,
                Statement = "Pointing to a photograph of a boy, Suresh said, 'He is the son of the only son of my mother.' How is Suresh related to that boy?",
                Options = McqOptions("Brother", "Uncle", "Father", "Grandfather"),
                CorrectOptionIndex = 2,
                Explanation = "'The only son of my mother' refers to Suresh himself. Therefore, the boy is Suresh's son, making Suresh his father."
            },
            new Question
            {
                Title = "Number Series: Multiply and Increment",
                Type = QuestionType.Mcq,
                Topic = "logical-reasoning",
                Difficulty = Difficulty.Easy,
                Statement = "Find the missing number in the sequence: 4, 9, 19, 39, 79, ?",
                Options = McqOptions("119", "139", "159", "169"),
                CorrectOptionIndex = 2,
                Explanation = "Each term follows the pattern (current * 2) + 1: 4*2+1=9, 9*2+1=19, 19*2+1=39, 39*2+1=79, 79*2+1=159."
            },
            new Question
            {
                Title = "Coding-Decoding: Backward Shift Cypher",
                Type = QuestionType.Mcq,
                Topic = "logical-reasoning",
                Difficulty = Difficulty.Medium,
                Statement = "In a certain code language, 'ROBUST' is written as 'QNATRS'. How will 'STABLE' be written in that same code?",
                Options = McqOptions("RSZAKD", "RTAAKD", "RSZBKD", "TUBCMF"),
                CorrectOptionIndex = 0,
                Explanation = "Each letter is shifted backward by 1 position (R->Q, O->N, B->A, U->T, S->R, T->S). Applying -1 to 'STABLE': S->R, T->S, A->Z, B->A, L->K, E->D = RSZAKD."
            },
            new Question
            {
                Title = "Direction Sense: Tracking Displacements",
                Type = QuestionType.Mcq,
                Topic = "logical-reasoning",
                Difficulty = Difficulty.Easy,
                Statement = "A person walks 20 meters North, turns right and walks 30 meters, then turns right again and walks 35 meters, and finally turns left and walks 15 meters. In which direction is the person now from the starting point?",
                Options = McqOptions("North-East", "South-East", "South-West", "North-West"),
                CorrectOptionIndex = 1,
                Explanation = "North-South net displacement: +20 - 35 = -15m (South). East-West net displacement: +30 + 15 = +45m (East). The person is located South-East of the starting point."
            },
            new Question
            {
                Title = "Seating Arrangement: Circular Table Alignment",
                Type = QuestionType.Mcq,
                Topic = "logical-reasoning",
                Difficulty = Difficulty.Hard,
                Statement = "Six friends A, B, C, D, E, and F sit around a circular table facing the center. B is between A and C. E is between D and F. D is to the immediate left of A. Who is sitting directly opposite to B?",
                Options = McqOptions("D", "E", "F", "C"),
                CorrectOptionIndex = 1,
                Explanation = "Arranging clockwise starting at A: A -> B -> C -> F -> E -> D. Since B is at position 2 and E is at position 5 (exactly opposite in a 6-seat circle), E sits directly opposite B."
            },

            // ==========================================
            // 3. VERBAL ABILITY (6 MCQs)
            // ==========================================
            new Question
            {
                Title = "Sentence Correction: Proximity Concord",
                Type = QuestionType.Mcq,
                Topic = "verbal",
                Difficulty = Difficulty.Medium,
                Statement = "Identify the grammatically correct sentence from the following options:",
                Options = McqOptions(
                    "Neither the manager nor the employees was available for comment.",
                    "Neither the manager nor the employees were available for comment.",
                    "Neither the employees nor the manager were available for comment.",
                    "Either the manager or the employees is available for comment."
                ),
                CorrectOptionIndex = 1,
                Explanation = "In 'neither... nor' and 'either... or' constructions, the verb agrees with the nearer subject. 'Employees' is plural and closest to the verb, so the plural verb 'were' is required."
            },
            new Question
            {
                Title = "Reading Comprehension: Core Thesis Deduction",
                Type = QuestionType.Mcq,
                Topic = "verbal",
                Difficulty = Difficulty.Medium,
                Statement = "\"While automation increases efficiency and lowers production costs, its rapid adoption risks exacerbating income inequality unless workforce retraining programs keep pace with technological displacement.\" Which statement most accurately reflects the author's primary assertion?",
                Options = McqOptions(
                    "Automation must be outlawed to safeguard traditional industrial employment.",
                    "Retraining programs are inherently ineffective at moderating displacement.",
                    "The economic advantages of automation must be balanced with proactive retraining to curb inequality.",
                    "Income inequality is an unavoidable and acceptable cost of technological advancement."
                ),
                CorrectOptionIndex = 2,
                Explanation = "The author explicitly links the benefits of automation to the necessity of workforce retraining to mitigate income inequality caused by displacement."
            },
            new Question
            {
                Title = "Idiomatic Expressions: 'Bite the Bullet'",
                Type = QuestionType.Mcq,
                Topic = "verbal",
                Difficulty = Difficulty.Easy,
                Statement = "What is the true meaning of the idiom 'to bite the bullet'?",
                Options = McqOptions(
                    "To provoke an unnecessary altercation",
                    "To endure a painful or difficult situation with fortitude",
                    "To speak impulsively without considering consequences",
                    "To make a disastrous financial investment"
                ),
                CorrectOptionIndex = 1,
                Explanation = "'To bite the bullet' means to face a grim or difficult situation with courage and stoicism."
            },
            new Question
            {
                Title = "Vocabulary: Antonym of Ephemeral",
                Type = QuestionType.Mcq,
                Topic = "verbal",
                Difficulty = Difficulty.Hard,
                Statement = "Choose the word most nearly opposite in meaning (antonym) to 'EPHEMERAL':",
                Options = McqOptions("Transient", "Perpetual", "Fleeting", "Evanescent"),
                CorrectOptionIndex = 1,
                Explanation = "'Ephemeral' means fleeting or short-lived. Its direct antonym is 'Perpetual', which means lasting indefinitely or forever."
            },
            new Question
            {
                Title = "Spotting Errors: Dangling Modifier Identification",
                Type = QuestionType.Mcq,
                Topic = "verbal",
                Difficulty = Difficulty.Medium,
                Statement = "Identify the segment containing an error: \"Having arrived late for the interview, (A) / the receptionist told him (B) / that the manager had already left. (C) / No error (D)\"",
                Options = McqOptions("Part A", "Part B", "Part C", "Part D"),
                CorrectOptionIndex = 0,
                Explanation = "Part A creates a dangling participle. As written, 'Having arrived late' improperly modifies 'the receptionist'. It should read: 'Because he arrived late for the interview, the receptionist told him...'"
            },
            new Question
            {
                Title = "Contextual Vocabulary: Rigorous Architecture Audit",
                Type = QuestionType.Mcq,
                Topic = "verbal",
                Difficulty = Difficulty.Easy,
                Statement = "Select the most appropriate word to complete the sentence: \"The engineering team conducted a _____ audit of the microservices architecture to detect vulnerabilities.\"",
                Options = McqOptions("superficial", "comprehensive", "precarious", "redundant"),
                CorrectOptionIndex = 1,
                Explanation = "'Comprehensive' signifies thorough, complete, and all-inclusive, which appropriately describes an in-depth security and architecture audit."
            },

            // ==========================================
            // 4. DSA & CS TECHNICAL FUNDAMENTALS (8 MCQs)
            // ==========================================
            new Question
            {
                Title = "OS: Coffman Deadlock Conditions",
                Type = QuestionType.Mcq,
                Topic = "dsa",
                Difficulty = Difficulty.Medium,
                Statement = "Which of the following is NOT one of the four Coffman conditions required for a deadlock to occur in an operating system?",
                Options = McqOptions("Mutual exclusion", "Hold and wait", "Preemption allowed", "Circular wait"),
                CorrectOptionIndex = 2,
                Explanation = "The four Coffman conditions are Mutual Exclusion, Hold and Wait, No Preemption, and Circular Wait. If resource preemption is permitted, deadlocks are broken."
            },
            new Question
            {
                Title = "OS: Virtual Memory Thrashing",
                Type = QuestionType.Mcq,
                Topic = "dsa",
                Difficulty = Difficulty.Medium,
                Statement = "What occurs during 'thrashing' in a virtual memory system?",
                Options = McqOptions(
                    "Processes spend more time paging in and out of secondary storage than executing instructions",
                    "A process attempts to access an unmapped virtual memory address resulting in a segmentation fault",
                    "The CPU scheduler enters an infinite spinlock waiting for I/O completion",
                    "Cache lines are invalidated simultaneously due to memory bus saturation"
                ),
                CorrectOptionIndex = 0,
                Explanation = "Thrashing happens when the working set of active processes exceeds physical memory, causing the OS to spend almost all CPU cycles swapping pages to and from disk."
            },
            new Question
            {
                Title = "DBMS: Transaction Isolation Levels",
                Type = QuestionType.Mcq,
                Topic = "dsa",
                Difficulty = Difficulty.Medium,
                Statement = "Which SQL transaction isolation level prevents 'Dirty Reads' but permits 'Non-Repeatable Reads'?",
                Options = McqOptions("Read Uncommitted", "Read Committed", "Repeatable Read", "Serializable"),
                CorrectOptionIndex = 1,
                Explanation = "Read Committed ensures that any data read has been committed at that instant, eliminating dirty reads. However, subsequent reads in the same transaction can observe modified values committed by other transactions."
            },
            new Question
            {
                Title = "DBMS: B+ Tree Indexing Rationale",
                Type = QuestionType.Mcq,
                Topic = "dsa",
                Difficulty = Difficulty.Hard,
                Statement = "Why are B+ trees predominantly preferred over standard B-trees for relational database indexes?",
                Options = McqOptions(
                    "B+ trees store data pointers in internal nodes, minimizing disk I/O for point queries",
                    "All actual records/pointers reside only in leaf nodes connected by a linked list, facilitating efficient range queries",
                    "B+ trees require no node rebalancing upon insertions or deletions",
                    "B+ trees use hashing rather than tree traversal to achieve O(1) search time"
                ),
                CorrectOptionIndex = 1,
                Explanation = "In a B+ tree, internal nodes store only routing keys, allowing higher fan-out. All data resides in leaf nodes linked as a contiguous list, making range scans exceptionally fast."
            },
            new Question
            {
                Title = "Networks: TCP vs UDP Transport Protocols",
                Type = QuestionType.Mcq,
                Topic = "dsa",
                Difficulty = Difficulty.Easy,
                Statement = "Which core property distinguishes TCP from UDP at the Transport Layer?",
                Options = McqOptions(
                    "TCP provides connectionless, best-effort packet delivery",
                    "TCP provides connection-oriented, reliable byte stream delivery with flow and congestion control",
                    "TCP operates directly on IP addresses without port numbers",
                    "TCP produces lower header overhead than UDP for real-time media streaming"
                ),
                CorrectOptionIndex = 1,
                Explanation = "TCP guarantees delivery, ordering, and flow/congestion control via connection establishment (3-way handshake). UDP provides lightweight, connectionless, best-effort datagram delivery."
            },
            new Question
            {
                Title = "Networks: DNS CNAME Record Resolution",
                Type = QuestionType.Mcq,
                Topic = "dsa",
                Difficulty = Difficulty.Medium,
                Statement = "Which DNS record type is utilized to map a domain alias to another canonical domain name?",
                Options = McqOptions("A record", "CNAME record", "MX record", "PTR record"),
                CorrectOptionIndex = 1,
                Explanation = "A CNAME (Canonical Name) record aliases one domain name to another canonical name. An A record maps a name directly to an IPv4 address."
            },
            new Question
            {
                Title = "DSA: Hash Table Asymptotic Complexity",
                Type = QuestionType.Mcq,
                Topic = "dsa",
                Difficulty = Difficulty.Easy,
                Statement = "What is the average time complexity of searching an element in a Hash Table, and what is its worst-case complexity when collisions are handled via separate chaining?",
                Options = McqOptions(
                    "Average: O(1), Worst: O(1)",
                    "Average: O(1), Worst: O(n)",
                    "Average: O(log n), Worst: O(n)",
                    "Average: O(log n), Worst: O(log n)"
                ),
                CorrectOptionIndex = 1,
                Explanation = "With uniform hashing, lookups average O(1). If all elements hash to the same bucket, the lookup traverses an O(n) linked list."
            },
            new Question
            {
                Title = "DSA: AVL Tree Balance Invariant",
                Type = QuestionType.Mcq,
                Topic = "dsa",
                Difficulty = Difficulty.Hard,
                Statement = "In an AVL self-balancing binary search tree, what is the maximum permissible absolute difference between the heights of the left and right subtrees for any node?",
                Options = McqOptions("0", "1", "2", "log(n)"),
                CorrectOptionIndex = 1,
                Explanation = "An AVL tree enforces a strict balance factor invariant where |height(left) - height(right)| <= 1 for every node in the tree."
            },

            // ==========================================
            // 5. CODING PROBLEMS (6 Problems)
            // ==========================================
            new Question
            {
                Title = "Two Sum",
                Type = QuestionType.Coding,
                Topic = "coding",
                Difficulty = Difficulty.Easy,
                Statement = "Given an array of integers `nums` and an integer `target`, return indices of the two numbers such that they add up to `target`.\n\nYou may assume that each input would have exactly one solution, and you may not use the same element twice.\n\nPrint or return the result as a JSON array of two indices `[i, j]`.",
                Language = "javascript",
                StarterCode = "function twoSum(nums, target) {\n  // Write your solution here\n  \n}",
                TestCases = CodingTestCases(
                    ("{\"nums\": [2, 7, 11, 15], \"target\": 9}", "[0, 1]", true),
                    ("{\"nums\": [3, 2, 4], \"target\": 6}", "[1, 2]", true),
                    ("{\"nums\": [3, 3], \"target\": 6}", "[0, 1]", false),
                    ("{\"nums\": [1, 5, 8, 12, 19], \"target\": 31}", "[3, 4]", false)
                ),
                Explanation = "Store each visited number and its index in a hash map. For each number x, check if (target - x) is in the map for an O(n) time and O(n) space solution."
            },
            new Question
            {
                Title = "Valid Parentheses",
                Type = QuestionType.Coding,
                Topic = "coding",
                Difficulty = Difficulty.Easy,
                Statement = "Given a string `s` containing just the characters `'('`, `')'`, `'{'`, `'}'`, `'['` and `']'`, determine if the input string is valid.\n\nAn input string is valid if:\n1. Open brackets must be closed by the same type of brackets.\n2. Open brackets must be closed in the correct order.\n3. Every close bracket has a corresponding open bracket of the same type.\n\nOutput `true` or `false`.",
                Language = "javascript",
                StarterCode = "function isValid(s) {\n  // Write your solution here\n  \n}",
                TestCases = CodingTestCases(
                    ("\"()\"", "true", true),
                    ("\"()[]{}\"", "true", true),
                    ("\"(]\"", "false", false),
                    ("\"([)]\"", "false", false)
                ),
                Explanation = "Iterate through the string with a stack. Push opening brackets and pop when encountering closing brackets, checking for matching pairs."
            },
            new Question
            {
                Title = "Reverse a String",
                Type = QuestionType.Coding,
                Topic = "coding",
                Difficulty = Difficulty.Easy,
                Statement = "Write a function that reverses a given string `s`.\n\nReturn the reversed string.",
                Language = "python",
                StarterCode = "def reverse_string(s: str) -> str:\n    # Write your solution here\n    pass",
                TestCases = CodingTestCases(
                    ("\"hello\"", "\"olleh\"", true),
                    ("\"world\"", "\"dlrow\"", true),
                    ("\"PlacePrep\"", "\"perpEcalP\"", false),
                    ("\"\"", "\"\"", false)
                ),
                Explanation = "In Python, this can be achieved using string slicing `s[::-1]` or two pointers swapping characters in O(n) time."
            },
            new Question
            {
                Title = "Palindrome Number",
                Type = QuestionType.Coding,
                Topic = "coding",
                Difficulty = Difficulty.Easy,
                Statement = "Given an integer `x`, return `true` if `x` is a palindrome, and `false` otherwise.\n\nAn integer is a palindrome when it reads the same forward and backward. Note that negative numbers are never palindromes.",
                Language = "javascript",
                StarterCode = "function isPalindrome(x) {\n  // Write your solution here\n  \n}",
                TestCases = CodingTestCases(
                    ("121", "true", true),
                    ("-121", "false", true),
                    ("10", "false", false),
                    ("1221", "true", false)
                ),
                Explanation = "Negative numbers and non-zero multiples of 10 cannot be palindromes. You can reverse half of the digits and compare with the remaining half to achieve O(log10(x)) time and O(1) space."
            },
            new Question
            {
                Title = "FizzBuzz",
                Type = QuestionType.Coding,
                Topic = "coding",
                Difficulty = Difficulty.Easy,
                Statement = "Given an integer `n`, return a string array `answer` (1-indexed) where:\n- `answer[i] == \"FizzBuzz\"` if `i` is divisible by 3 and 5.\n- `answer[i] == \"Fizz\"` if `i` is divisible by 3.\n- `answer[i] == \"Buzz\"` if `i` is divisible by 5.\n- `answer[i] == i.toString()` if none of the above conditions apply.\n\nReturn the answer as a JSON array.",
                Language = "javascript",
                StarterCode = "function fizzBuzz(n) {\n  // Write your solution here\n  \n}",
                TestCases = CodingTestCases(
                    ("3", "[\"1\", \"2\", \"Fizz\"]", true),
                    ("5", "[\"1\", \"2\", \"Fizz\", \"4\", \"Buzz\"]", true),
                    ("15", "[\"1\", \"2\", \"Fizz\", \"4\", \"Buzz\", \"Fizz\", \"7\", \"8\", \"Fizz\", \"Buzz\", \"11\", \"Fizz\", \"13\", \"14\", \"FizzBuzz\"]", false)
                ),
                Explanation = "Loop through numbers from 1 to n. Test divisibility by 15 first, then 3, then 5, falling back to string conversion of the index."
            },
            new Question
            {
                Title = "Maximum Subarray Sum",
                Type = QuestionType.Coding,
                Topic = "coding",
                Difficulty = Difficulty.Medium,
                Statement = "Given an integer array `nums`, find the subarray with the largest sum, and return its sum.\n\nA subarray is a contiguous non-empty sequence of elements within an array.",
                Language = "python",
                StarterCode = "def max_sub_array(nums: list[int]) -> int:\n    # Write your solution here\n    pass",
                TestCases = CodingTestCases(
                    ("[-2, 1, -3, 4, -1, 2, 1, -5, 4]", "6", true),
                    ("[1]", "1", true),
                    ("[5, 4, -1, 7, 8]", "23", false),
                    ("[-3, -2, -1]", "-1", false)
                ),
                Explanation = "Kadane's algorithm maintains `current_sum = max(num, current_sum + num)` and updates `max_sum = max(max_sum, current_sum)` in single-pass O(n) time."
            },

            // ==========================================
            // 6. INTERVIEW PROMPTS (3 Prompts)
            // ==========================================
            new Question
            {
                Title = "Behavioral: Resolving Team Conflict",
                Type = QuestionType.InterviewPrompt,
                Topic = "interview-prep",
                Difficulty = Difficulty.Medium,
                Statement = "Describe a situation where you encountered a technical disagreement or conflict within your team during a project. How did you handle the situation, and what was the outcome?",
                ExpectedPoints = ChecklistPoints(
                    "Situation: Clearly established the context of the project and source of disagreement.",
                    "Task: Defined personal role and responsibility in addressing the conflict constructively.",
                    "Action: Practiced active listening and evaluated objective technical trade-offs with data.",
                    "Collaboration: Reached alignment without escalating tensions or compromising team morale.",
                    "Result: Articulated the project outcome, delivery impact, and key retrospective lessons."
                ),
                Explanation = "Structure response using the STAR framework (Situation, Task, Action, Result). Highlight empathy, objective benchmark comparison, and team cohesion over personal victory."
            },
            new Question
            {
                Title = "Frontend: React Virtual DOM Architecture",
                Type = QuestionType.InterviewPrompt,
                Topic = "interview-prep",
                Difficulty = Difficulty.Medium,
                Statement = "Explain how the Virtual DOM works in modern web frameworks like React. What performance advantages does it offer, and what are its overhead trade-offs compared to direct DOM manipulation?",
                ExpectedPoints = ChecklistPoints(
                    "Virtual DOM concept: In-memory JavaScript tree representation of UI components.",
                    "Reconciliation process: Heuristic diffing algorithm comparing previous and next state trees.",
                    "Batching and patching: Consolidates updates and minimizes expensive browser reflows/repaints.",
                    "Performance trade-offs: Memory consumption of duplicate trees and diffing overhead on simple UIs.",
                    "Comparison with alternatives: Contrasts declarative VDOM with compile-time reactivity (e.g., Svelte, SolidJS)."
                ),
                Explanation = "Demonstrates foundational understanding that Virtual DOM provides declarative ergonomics and predictability, not necessarily faster raw rendering than carefully hand-tuned direct DOM operations."
            },
            new Question
            {
                Title = "Database: Index Optimization Strategies",
                Type = QuestionType.InterviewPrompt,
                Topic = "interview-prep",
                Difficulty = Difficulty.Medium,
                Statement = "You are tasked with optimizing a slow-running SQL query on a table containing 50 million records. Walk through your systematic diagnostic process and discuss indexing strategies such as composite and covering indexes.",
                ExpectedPoints = ChecklistPoints(
                    "Query diagnostics: Evaluates execution plan using EXPLAIN ANALYZE for sequential scans.",
                    "Index types: Selects appropriate index structure (B-Tree, Hash, GIN) based on query operators.",
                    "Composite indexes: Orders index columns according to the Leftmost Prefix Rule and cardinality.",
                    "Covering indexes: Employs INCLUDE clauses to satisfy queries directly from index pages without table lookups.",
                    "Write overhead trade-offs: Balances read performance against INSERT/UPDATE latency and storage consumption."
                ),
                Explanation = "Showcases real-world database tuning proficiency: reading execution plans, ordering index keys by selective predicates, and recognizing write amplification penalties."
            },

            // ==========================================
            // 7. SYSTEM DESIGN PROMPTS (3 Prompts)
            // ==========================================
            new Question
            {
                Title = "System Design: Scalable URL Shortener",
                Type = QuestionType.InterviewPrompt,
                Topic = "system-design",
                Difficulty = Difficulty.Medium,
                Statement = "Design a scalable URL shortening service similar to Bitly (e.g., converting long URLs into a 7-character short alias). Discuss capacity estimations, hashing vs counter-based encoding, database schema, and caching.",
                ExpectedPoints = ChecklistPoints(
                    "Capacity estimation: Calculates read/write ratios (e.g., 100:1 read-heavy) and storage requirements over 5 years.",
                    "Key generation: Compares Base62 counter generation (with KGS or Snowflake ID) vs MD5/SHA256 truncation.",
                    "Data storage: Schema containing id, short_key, original_url, user_id, created_at, and expires_at.",
                    "Caching tier: Utilizes Redis LRU cache to store the top 20% most active URLs.",
                    "Redirect mechanics: Analyzes 301 Moved Permanently (browser cached) vs 302 Found (server hit for analytics)."
                ),
                Explanation = "Key criteria: 301 vs 302 redirect trade-offs, collision prevention with centralized/distributed key generation service, and cache invalidation."
            },
            new Question
            {
                Title = "System Design: Distributed Rate Limiter",
                Type = QuestionType.InterviewPrompt,
                Topic = "system-design",
                Difficulty = Difficulty.Hard,
                Statement = "Design a distributed API rate limiter to protect backend services from abusive traffic and denial-of-service spikes. Discuss rate limiting algorithms, distributed synchronization, and failure modes.",
                ExpectedPoints = ChecklistPoints(
                    "Algorithm comparison: Contrasts Token Bucket, Leaking Bucket, Fixed Window, and Sliding Window Counter.",
                    "State store: Uses Redis with Lua scripts for atomic increments and TTL expiration.",
                    "Distributed challenges: Tackles race conditions, network latency, and synchronization across multiple gateway instances.",
                    "Failure resilience: Implements fail-open vs fail-close policies when the caching layer becomes unreachable.",
                    "Client contract: Returns standard HTTP 429 Too Many Requests with X-RateLimit headers and Retry-After."
                ),
                Explanation = "Evaluates architectural trade-offs: memory footprint of sliding window vs burstiness of fixed window, atomic Lua scripting in Redis, and graceful degradation."
            },
            new Question
            {
                Title = "System Design: High-Throughput Notification Service",
                Type = QuestionType.InterviewPrompt,
                Topic = "system-design",
                Difficulty = Difficulty.Hard,
                Statement = "Design a multi-channel notification platform (Push, SMS, Email) delivering millions of notifications daily with prioritization, rate-limiting, and deduplication.",
                ExpectedPoints = ChecklistPoints(
                    "Decoupled architecture: Uses message queues (Kafka / RabbitMQ) to separate notification ingestion from dispatch workers.",
                    "Deduplication: Employs distributed Redis hashes/keys to ensure idempotent delivery within a deduplication window.",
                    "Priority queues: Segregates critical transactional messages (OTPs) from low-priority marketing blasts.",
                    "Third-party integrations: Manages vendor gateways (Twilio, SendGrid, FCM) with circuit breakers and fallback providers.",
                    "Dead Letter Queue (DLQ): Routes poisoned or repeatedly failed messages for manual inspection and telemetry."
                ),
                Explanation = "Assesses message broker segregation, handling external vendor rate limits, idempotent dispatching, and reliability engineering with dead letter queues."
            },

            // ==========================================
            // 8. WEEK-10 FILL — broader topic coverage
            // ==========================================
            new Question
            {
                Title = "Time, Speed & Distance: Average Speed",
                Type = QuestionType.Mcq,
                Topic = "quantitative",
                Difficulty = Difficulty.Easy,
                Statement = "A car travels 60 km at 30 km/h and another 60 km at 60 km/h. What is the average speed for the whole journey?",
                Options = McqOptions("40 km/h", "45 km/h", "50 km/h", "55 km/h"),
                CorrectOptionIndex = 0,
                Explanation = "Total distance 120 km. Total time = 2 + 1 = 3 hours. Average speed = 120 / 3 = 40 km/h — not the arithmetic mean of the two speeds."
            },
            new Question
            {
                Title = "Ratio & Proportion: Sharing an Amount",
                Type = QuestionType.Mcq,
                Topic = "quantitative",
                Difficulty = Difficulty.Easy,
                Statement = "Divide $900 among A, B and C in the ratio 2 : 3 : 4. What is B's share?",
                Options = McqOptions("$200", "$300", "$400", "$450"),
                CorrectOptionIndex = 1,
                Explanation = "Total parts = 9, so one part is $100. B gets 3 parts = $300."
            },
            new Question
            {
                Title = "Coding-Decoding: Letter Shift",
                Type = QuestionType.Mcq,
                Topic = "logical-reasoning",
                Difficulty = Difficulty.Medium,
                Statement = "If CAT is coded as DBU, how would DOG be coded using the same rule?",
                Options = McqOptions("EPH", "ENH", "FPI", "DPI"),
                CorrectOptionIndex = 0,
                Explanation = "Each letter moves one step forward in the alphabet: D→E, O→P, G→H, giving EPH."
            },
            new Question
            {
                Title = "Number Series: Alternate Differences",
                Type = QuestionType.Mcq,
                Topic = "logical-reasoning",
                Difficulty = Difficulty.Medium,
                Statement = "Find the next number in the series: 3, 6, 11, 18, 27, ?",
                Options = McqOptions("36", "38", "40", "42"),
                CorrectOptionIndex = 1,
                Explanation = "Differences are 3, 5, 7, 9 — the next odd difference is 11, so 27 + 11 = 38."
            },
            new Question
            {
                Title = "Verbal: Choosing the Precise Word",
                Type = QuestionType.Mcq,
                Topic = "verbal",
                Difficulty = Difficulty.Easy,
                Statement = "Choose the word most nearly opposite in meaning to 'scarce'.",
                Options = McqOptions("Rare", "Plentiful", "Costly", "Fragile"),
                CorrectOptionIndex = 1,
                Explanation = "Scarce means in short supply; plentiful means available in large quantities."
            },
            new Question
            {
                Title = "Verbal: Spotting the Error",
                Type = QuestionType.Mcq,
                Topic = "verbal",
                Difficulty = Difficulty.Medium,
                Statement = "Identify the error: 'Neither of the candidates were able to answer the question.'",
                Options = McqOptions("No error", "Neither", "were able", "the question"),
                CorrectOptionIndex = 2,
                Explanation = "'Neither' is singular, so the verb should be 'was able', not 'were able'."
            },
            new Question
            {
                Title = "DSA: Stack Ordering",
                Type = QuestionType.Mcq,
                Topic = "dsa",
                Difficulty = Difficulty.Easy,
                Statement = "Items are pushed onto a stack in the order A, B, C. In what order are they popped?",
                Options = McqOptions("A, B, C", "C, B, A", "B, A, C", "A, C, B"),
                CorrectOptionIndex = 1,
                Explanation = "A stack is last-in, first-out, so C comes off first, then B, then A."
            },
            new Question
            {
                Title = "DSA: Binary Tree Traversal",
                Type = QuestionType.Mcq,
                Topic = "dsa",
                Difficulty = Difficulty.Medium,
                Statement = "For a binary search tree, which traversal visits nodes in sorted order?",
                Options = McqOptions("Preorder", "Inorder", "Postorder", "Level order"),
                CorrectOptionIndex = 1,
                Explanation = "Inorder (left, root, right) visits a BST's keys in ascending order."
            },
            new Question
            {
                Title = "Coding: Reverse a String",
                Type = QuestionType.Coding,
                Topic = "coding",
                Difficulty = Difficulty.Easy,
                Statement = "Write a function `reverse(s)` that returns the input string with its characters in reverse order.",
                Language = "javascript",
                StarterCode = "function reverse(s) {\n  // your code here\n}",
                TestCases = CodingTestCases(
                    ("abc", "cba", true),
                    ("hello", "olleh", false),
                    ("a", "a", false))
            },
            new Question
            {
                Title = "Coding: Count Vowels",
                Type = QuestionType.Coding,
                Topic = "coding",
                Difficulty = Difficulty.Easy,
                Statement = "Write a function `countVowels(s)` that returns how many vowels (a, e, i, o, u, case-insensitive) appear in the string.",
                Language = "javascript",
                StarterCode = "function countVowels(s) {\n  // your code here\n}",
                TestCases = CodingTestCases(
                    ("hello", "2", true),
                    ("AEIOU", "5", false),
                    ("bcdfg", "0", false))
            },
            new Question
            {
                Title = "CS Fundamentals: Process vs Thread",
                Type = QuestionType.Mcq,
                Topic = "cs-fundamentals",
                Difficulty = Difficulty.Medium,
                Statement = "Which statement about processes and threads is correct?",
                Options = McqOptions(
                    "Threads in the same process share its address space",
                    "Each thread has its own separate address space",
                    "A process cannot contain more than one thread",
                    "Threads never share any resources"),
                CorrectOptionIndex = 0,
                Explanation = "Threads within one process share memory and file descriptors; processes have separate address spaces."
            },
            new Question
            {
                Title = "CS Fundamentals: Normalization Goal",
                Type = QuestionType.Mcq,
                Topic = "cs-fundamentals",
                Difficulty = Difficulty.Medium,
                Statement = "What is the primary goal of database normalization?",
                Options = McqOptions(
                    "Increase query speed at any cost",
                    "Reduce redundancy and improve data integrity",
                    "Remove all foreign keys",
                    "Store data only in memory"),
                CorrectOptionIndex = 1,
                Explanation = "Normalization organises tables to minimise duplicate data and the anomalies that come with it."
            },
            new Question
            {
                Title = "A project you are proud of",
                Type = QuestionType.InterviewPrompt,
                Topic = "interview-prep",
                Difficulty = Difficulty.Medium,
                Statement = "Walk me through a project you are proud of. What was your contribution and what would you change?",
                ExpectedPoints = ChecklistPoints(
                    "Described the problem and why it mattered",
                    "Explained your specific contribution",
                    "Named a real trade-off or constraint",
                    "Reflected honestly on what you would change"
                )
            },
            new Question
            {
                Title = "How do you handle feedback?",
                Type = QuestionType.InterviewPrompt,
                Topic = "interview-prep",
                Difficulty = Difficulty.Easy,
                Statement = "Tell me about a time feedback changed how you worked.",
                ExpectedPoints = ChecklistPoints(
                    "Gave a concrete example",
                    "Showed you listened without defending",
                    "Described the change you made",
                    "Noted the outcome"
                )
            },
            new Question
            {
                Title = "System Design: Caching Layer",
                Type = QuestionType.InterviewPrompt,
                Topic = "system-design",
                Difficulty = Difficulty.Medium,
                Statement = "You are adding a cache to a read-heavy service. What would you cache, where, and how would you handle staleness?",
                ExpectedPoints = ChecklistPoints(
                    "Identified what is safe to cache",
                    "Chose a cache location and eviction policy",
                    "Addressed invalidation and staleness",
                    "Considered failure modes"
                )
            },
            new Question
            {
                Title = "System Design: Login Service",
                Type = QuestionType.InterviewPrompt,
                Topic = "system-design",
                Difficulty = Difficulty.Hard,
                Statement = "Design a login service that supports password sign-in and stays responsive during a credential-stuffing spike.",
                ExpectedPoints = ChecklistPoints(
                    "Modelled credential storage safely",
                    "Addressed rate limiting and lockout",
                    "Discussed session or token lifecycle",
                    "Handled abuse without hurting legitimate users"
                )
            }
        ];
    }
}
