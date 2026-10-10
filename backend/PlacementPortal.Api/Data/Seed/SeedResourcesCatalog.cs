using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Domain.Enums;

namespace PlacementPortal.Api.Data.Seed;

public static class SeedResourcesCatalog
{
    public static IReadOnlyList<Resource> GetInitialResources(int createdById)
    {
        return
        [
            // ==========================================
            // 1. DATA STRUCTURES & ALGORITHMS (dsa)
            // ==========================================
            new Resource
            {
                Title = "DSA Cheatsheet: Essential Patterns & Complexity Guide",
                Topic = TopicConstants.Dsa,
                Format = ResourceFormat.Markdown,
                Content = """
                # Data Structures & Algorithms: Essential Patterns & Complexity

                Mastering Data Structures and Algorithms requires recognizing core patterns and understanding time/space trade-offs.

                ## 1. Complexity Reference Matrix

                | Data Structure | Access | Search | Insertion | Deletion |
                |---|---|---|---|---|
                | Array | O(1) | O(n) | O(n) | O(n) |
                | Hash Table | O(1) avg | O(1) avg | O(1) avg | O(1) avg |
                | Binary Search Tree | O(log n) avg | O(log n) avg | O(log n) avg | O(log n) avg |
                | Min/Max Heap | O(1) peek | O(n) | O(log n) push | O(log n) pop |

                ## 2. Essential Problem Solving Patterns

                ### Two-Pointer Technique (Sorted Arrays)
                Used for pair sums, palindrome verification, and partition algorithms.

                ```python
                def two_sum_sorted(nums: list[int], target: int) -> list[int]:
                    left, right = 0, len(nums) - 1
                    while left < right:
                        curr = nums[left] + nums[right]
                        if curr == target:
                            return [left, right]
                        elif curr < target:
                            left += 1
                        else:
                            right -= 1
                    return []
                ```

                ### Sliding Window (Subarrays / Substrings)
                Ideal for finding maximum sum subarray of size k, longest substring without repeating characters, and minimum window substrings.

                ### Binary Search Template
                ```python
                def binary_search(nums: list[int], target: int) -> int:
                    low, high = 0, len(nums) - 1
                    while low <= high:
                        mid = low + (high - low) // 2
                        if nums[mid] == target:
                            return mid
                        elif nums[mid] < target:
                            low = mid + 1
                        else:
                            high = mid - 1
                    return -1
                ```

                ## 3. Placement Preparation Checklist
                - [ ] Implement quicksort, mergesort, and binary search from memory
                - [ ] Practice DFS and BFS across binary trees and undirected graphs
                - [ ] Master Dynamic Programming state definitions (0/1 Knapsack, LCS, LIS)
                - [ ] Always analyze edge cases: empty array, single element, duplicates, and integer overflow
                """,
                Url = null,
                CreatedById = createdById,
                UpvoteCount = 0
            },
            new Resource
            {
                Title = "NeetCode 150 - Curated Coding Interview Practice Roadmap",
                Topic = TopicConstants.Dsa,
                Format = ResourceFormat.Link,
                Content = null,
                Url = "https://neetcode.io/practice",
                CreatedById = createdById,
                UpvoteCount = 0
            },

            // ==========================================
            // 2. DATABASE MANAGEMENT SYSTEMS (dbms)
            // ==========================================
            new Resource
            {
                Title = "DBMS Interview Guide: ACID, Indexing, and Normalization",
                Topic = TopicConstants.Dbms,
                Format = ResourceFormat.Markdown,
                Content = """
                # Database Management Systems (DBMS) Placement Guide

                Database architecture and SQL queries are frequently tested in technical rounds. Focus on transactions, indexing, and normal forms.

                ## 1. ACID Properties & Transactions
                - **Atomicity**: All operations in a transaction succeed, or the entire transaction is rolled back (all-or-nothing).
                - **Consistency**: Database transitions from one valid state to another, preserving all constraints and triggers.
                - **Isolation**: Concurrent transactions execute without cross-interference.
                - **Durability**: Committed data survives system crashes or restarts.

                ### SQL Transaction Isolation Levels

                | Isolation Level | Dirty Read | Non-Repeatable Read | Phantom Read |
                |---|---|---|---|
                | Read Uncommitted | Allowed | Allowed | Allowed |
                | Read Committed | Prevented | Allowed | Allowed |
                | Repeatable Read | Prevented | Prevented | Allowed |
                | Serializable | Prevented | Prevented | Prevented |

                ## 2. Database Normalization (1NF to BCNF)
                1. **1NF**: Atomic values in columns; each record unique.
                2. **2NF**: In 1NF and no partial dependency (non-prime attributes fully dependent on whole primary key).
                3. **3NF**: In 2NF and no transitive dependency ($X \to Y$ and $Y \to Z$).
                4. **BCNF**: For every functional dependency $X \to Y$, $X$ must be a super key.

                ## 3. Indexing Internals: B+ Trees vs Hash Indexes
                - **B+ Tree Index**: Optimized for range queries (`BETWEEN`, `>`, `<`) and sorting (`ORDER BY`). Leaves form a doubly-linked list.
                - **Hash Index**: $O(1)$ point lookups (`=` operator), but unusable for range queries.

                ```sql
                -- Example: Composite index covering filter and sort
                CREATE INDEX idx_student_dept_gpa ON student (department_id, gpa DESC);
                ```

                ## 4. Key Interview Questions Checklist
                - [ ] Difference between clustered and non-clustered indexes
                - [ ] Explain pessimistic vs optimistic concurrency control
                - [ ] Explain Deadlock detection and prevention techniques in DBMS
                """,
                Url = null,
                CreatedById = createdById,
                UpvoteCount = 0
            },
            new Resource
            {
                Title = "Use The Index, Luke! - Complete Guide to Database Performance",
                Topic = TopicConstants.Dbms,
                Format = ResourceFormat.Link,
                Content = null,
                Url = "https://use-the-index-luke.com",
                CreatedById = createdById,
                UpvoteCount = 0
            },

            // ==========================================
            // 3. OPERATING SYSTEMS (os)
            // ==========================================
            new Resource
            {
                Title = "Operating Systems Core Concepts: Processes, Threads & Concurrency",
                Topic = TopicConstants.Os,
                Format = ResourceFormat.Markdown,
                Content = """
                # Operating Systems (OS) Core Placement Notes

                Operating system fundamentals bridge software and hardware. Focus on processes, synchronization, memory management, and deadlock conditions.

                ## 1. Process vs Thread Architecture

                | Attribute | Process | Thread |
                |---|---|---|
                | Memory | Isolated address space (code, data, heap) | Shared heap and global memory; private stack |
                | Creation Overhead | High (fork/exec syscalls) | Low (lightweight execution unit) |
                | Communication | Inter-Process Communication (IPC, sockets, pipes) | Shared memory variables / mutexes |
                | Context Switch | Heavy (flushes TLB, cache misses) | Fast (registers and stack pointer only) |

                ## 2. Process Synchronization & Deadlocks

                ### Four Coffman Conditions for Deadlock
                1. **Mutual Exclusion**: At least one resource held in non-shareable mode.
                2. **Hold and Wait**: Process holding resources while requesting additional ones.
                3. **No Preemption**: Resources cannot be forcibly taken; only released voluntarily.
                4. **Circular Wait**: Set of processes waiting on each other in a closed loop.

                ### Classic Synchronization Primitives
                - **Mutex**: Binary lock with ownership semantics (only acquiring thread can unlock).
                - **Semaphore**: Counting integer with atomic `wait()` (P) and `signal()` (V) operations.
                - **Spinlock**: Busy-waiting loop, efficient only when hold times are extremely brief.

                ## 3. Virtual Memory & Paging
                - **Paging**: Fixed-size memory blocks (pages in virtual memory, frames in physical RAM).
                - **TLB (Translation Lookaside Buffer)**: Hardware cache for virtual-to-physical address mapping.
                - **Page Fault**: Hardware interrupt when requested page is not in physical RAM, forcing disk swap.
                - **Thrashing**: State where system spends more time swapping pages than executing instructions.

                ## 4. Placement Revision Checklist
                - [ ] Differentiate between user mode and kernel mode (ring 0 vs ring 3)
                - [ ] Explain Belady's Anomaly in FIFO page replacement
                - [ ] Know CPU scheduling policies: FCFS, SJF, SRTF, and Round Robin
                """,
                Url = null,
                CreatedById = createdById,
                UpvoteCount = 0
            },
            new Resource
            {
                Title = "Operating Systems: Three Easy Pieces (OSTEP)",
                Topic = TopicConstants.Os,
                Format = ResourceFormat.Link,
                Content = null,
                Url = "https://pages.cs.wisc.edu/~remzi/OSTEP/",
                CreatedById = createdById,
                UpvoteCount = 0
            },

            // ==========================================
            // 4. COMPUTER NETWORKS (cn)
            // ==========================================
            new Resource
            {
                Title = "Computer Networks Placement Notes: OSI, TCP/IP & HTTP Protocols",
                Topic = TopicConstants.Cn,
                Format = ResourceFormat.Markdown,
                Content = """
                # Computer Networks (CN) Comprehensive Revision

                Networking questions test theoretical layer models and practical communication protocols used in modern web applications.

                ## 1. OSI vs TCP/IP Protocol Stack

                | OSI Layer | TCP/IP Layer | Key Protocols | Data Unit |
                |---|---|---|---|
                | Application, Presentation, Session | Application | HTTP, HTTPS, DNS, SSH, FTP, SMTP | Message |
                | Transport | Transport | TCP, UDP | Segment / Datagram |
                | Network | Internet | IP (IPv4/IPv6), ICMP, ARP | Packet |
                | Data Link, Physical | Network Access | Ethernet, Wi-Fi (802.11), MAC | Frame / Bit |

                ## 2. Transport Layer: TCP vs UDP

                ### TCP 3-Way Handshake
                1. **Client -> Server**: `SYN` (seq = x)
                2. **Server -> Client**: `SYN-ACK` (seq = y, ack = x + 1)
                3. **Client -> Server**: `ACK` (ack = y + 1)

                ### TCP 4-Way Termination
                1. **Client -> Server**: `FIN` (seq = u)
                2. **Server -> Client**: `ACK` (ack = u + 1)
                3. **Server -> Client**: `FIN` (seq = v)
                4. **Client -> Server**: `ACK` (ack = v + 1)

                ### Comparison
                - **TCP**: Connection-oriented, reliable, ordered delivery, flow control (sliding window), congestion control.
                - **UDP**: Connectionless, unreliable, low latency, no retransmissions, suited for streaming and DNS.

                ## 3. What Happens When You Type a URL in a Browser?
                1. **DNS Lookup**: Browser cache -> OS cache -> Router cache -> Recursive resolver -> Authoritative DNS.
                2. **TCP Connection**: 3-Way handshake with destination IP on port 443.
                3. **TLS Handshake**: Certificate verification, asymmetric key exchange, symmetric session key derivation.
                4. **HTTP Request/Response**: Client sends `GET /`, server responds with HTML content.
                5. **Browser Rendering**: Parsing HTML/CSS, building DOM/CSSOM, layout tree, and painting.

                ## 4. Revision Checklist
                - [ ] Explain CIDR subnetting and calculate network addresses
                - [ ] Differentiate between HTTP/1.1 (pipelining), HTTP/2 (multiplexing), and HTTP/3 (QUIC)
                - [ ] Understand symmetric vs asymmetric encryption in HTTPS
                """,
                Url = null,
                CreatedById = createdById,
                UpvoteCount = 0
            },
            new Resource
            {
                Title = "Beej's Guide to Network Programming",
                Topic = TopicConstants.Cn,
                Format = ResourceFormat.Link,
                Content = null,
                Url = "https://beej.us/guide/bgnet/",
                CreatedById = createdById,
                UpvoteCount = 0
            },

            // ==========================================
            // 5. GENERAL APTITUDE (aptitude)
            // ==========================================
            new Resource
            {
                Title = "Campus Aptitude Mastery: Speed Math, Formulas & Reasoning Rules",
                Topic = TopicConstants.Aptitude,
                Format = ResourceFormat.Markdown,
                Content = """
                # Quantitative Aptitude & Logical Reasoning Mastery Guide

                Online aptitude tests are the primary filtering round for campus placements. Speed and pattern recognition are critical.

                ## 1. High-Frequency Quantitative Formulas

                ### Percentages, Profit & Loss
                - **Percentage Change**: $\\frac{|\\text{New} - \\text{Old}|}{\\text{Old}} \\times 100\\%$
                - **Successive Percentage Change**: $a + b + \\frac{ab}{100}\\%$
                - **Profit Percentage**: $\\frac{\\text{SP} - \\text{CP}}{\\text{CP}} \\times 100$

                ### Time, Speed, and Distance
                - **Average Speed (equal distance $d$)**: $\\frac{2xy}{x + y}$ (where $x$ and $y$ are speeds)
                - **Relative Speed**:
                  - Opposite direction: $S_1 + S_2$
                  - Same direction: $|S_1 - S_2|$

                ### Time & Work
                - If A finishes work in $n$ days, A's 1-day work = $\\frac{1}{n}$.
                - If A and B work together: combined rate = $\\frac{1}{A} + \\frac{1}{B} = \\frac{A + B}{AB}$; Total days = $\\frac{AB}{A + B}$.

                ## 2. Logical Reasoning Core Techniques
                - **Syllogisms**: Use Venn diagrams to test universal affirmatives ("All A are B") vs particular affirmatives ("Some A are B"). Never assume real-world facts outside the premises.
                - **Blood Relations**: Draw family tree diagrams with levels for generations and symbols ($+$ for male, $-$ for female, $=$ for spouses).
                - **Seating Arrangement**: Always begin with definite clues (fixed positions) rather than conditional clues ("X is near Y").

                ## 3. Test-Taking Strategy
                - **20-Second Rule**: If you cannot determine the solution path in 20 seconds, flag and skip.
                - **Elimination**: Plug answer choices into equations starting with choice B or C.
                - **Daily Drill**: Solve 20 quantitative + 15 reasoning questions daily under timed conditions.
                """,
                Url = null,
                CreatedById = createdById,
                UpvoteCount = 0
            },
            new Resource
            {
                Title = "IndiaBIX - Quantitative Aptitude & Reasoning Hub",
                Topic = TopicConstants.Aptitude,
                Format = ResourceFormat.Link,
                Content = null,
                Url = "https://www.indiabix.com/aptitude/questions-and-answers/",
                CreatedById = createdById,
                UpvoteCount = 0
            },

            // ==========================================
            // 6. SYSTEM DESIGN (system-design)
            // ==========================================
            new Resource
            {
                Title = "System Design Foundations: Scalability, Caching & Microservices",
                Topic = TopicConstants.SystemDesign,
                Format = ResourceFormat.Markdown,
                Content = """
                # System Design Foundations for Placement & Early Career

                System design interviews assess architectural thinking, understanding of distributed systems, and handling scale.

                ## 1. Core Architectural Concepts

                ### Scaling Patterns
                - **Vertical Scaling (Scale Up)**: Adding CPU, RAM, or storage to a single server. Limited by hardware ceiling; single point of failure (SPOF).
                - **Horizontal Scaling (Scale Out)**: Adding more commodity nodes behind a load balancer. Requires stateless application tiers.

                ### Load Balancing Strategies
                - Round Robin / Weighted Round Robin
                - Least Connections / Least Response Time
                - Consistent Hashing (essential for caching tiers and distributed sharding)

                ## 2. Caching Strategies & Invalidation
                Caching dramatically reduces database latency and read throughput pressure.

                | Strategy | How It Works | Trade-offs |
                |---|---|---|
                | Cache-Aside | App reads cache; on miss reads DB, populates cache | Eventual consistency; cache misses incur dual latency |
                | Read-Through | App queries cache; cache provider fetches from DB | Simplified app code; cache miss latency |
                | Write-Through | Data written to cache and DB synchronously | High write latency; guaranteed consistency |
                | Write-Behind (Write-Back) | Data written to cache, asynchronously flushed to DB | Fast writes; risk of data loss on crash |

                ## 3. Distributed Systems: CAP Theorem
                In any asynchronous network subject to partitions ($P$):
                - **Consistency (CP)**: Every read receives the most recent write or an error (e.g., Google Spanner, MongoDB with majority write).
                - **Availability (AP)**: Every non-failing node returns a response, but data may be stale (e.g., Apache Cassandra, DynamoDB).
                - *Network Partitions are unavoidable in physical networks; systems must choose between C and A during network splits.*

                ## 4. 45-Minute Interview Framework
                1. **Requirements Clarification (5 mins)**: Functional requirements, scale estimation (QPS, DAU, storage over 5 years).
                2. **High-Level Design (10 mins)**: API contracts, core components (Client -> CDN -> Load Balancer -> Service -> DB).
                3. **Deep Dive & Data Models (20 mins)**: Database schema, indexing, caching layer, partitioning scheme.
                4. **Bottlenecks & Fault Tolerance (10 mins)**: Replication, failover, rate limiting, and observability.
                """,
                Url = null,
                CreatedById = createdById,
                UpvoteCount = 0
            },
            new Resource
            {
                Title = "The System Design Primer by Donne Martin",
                Topic = TopicConstants.SystemDesign,
                Format = ResourceFormat.Link,
                Content = null,
                Url = "https://github.com/donnemartin/system-design-primer",
                CreatedById = createdById,
                UpvoteCount = 0
            },

            // ==========================================
            // 7. HR & BEHAVIORAL INTERVIEWS (hr)
            // ==========================================
            new Resource
            {
                Title = "HR & Behavioral Interview Playbook: The STAR Method",
                Topic = TopicConstants.Hr,
                Format = ResourceFormat.Markdown,
                Content = """
                # HR & Behavioral Interview Playbook

                Behavioral rounds determine culture fit, communication, and leadership potential. Prepare structured stories in advance.

                ## 1. The STAR Technique

                Use the STAR framework for any question starting with *"Tell me about a time when..."*:

                - **Situation (15%)**: Set the context clearly. Specify the project, timeline, and company/academic setting.
                - **Task (15%)**: State the specific challenge, goal, or problem you were responsible for solving.
                - **Action (50%)**: Detail the steps **you** took. Use *"I"* rather than *"we"*. Highlight technical decisions, negotiations, and problem-solving.
                - **Result (20%)**: Quantify the outcome (e.g., *"reduced latency by 35%"*, *"delivered project 3 days ahead of deadline"*). Share what you learned.

                ## 2. Common Behavioral Questions & Strategy

                ### "Tell me about yourself"
                Follow the **Present-Past-Future** arc:
                1. **Present**: Current degree, specialization, and core technical strengths.
                2. **Past**: Notable project, internship, or hackathon where you solved a real problem.
                3. **Future**: Why this company and role align with your growth trajectory. Keep under 90 seconds.

                ### "What is your greatest weakness?"
                Choose a genuine area of improvement that is not a core requirement of the role, and emphasize the proactive steps you are taking to mitigate it.
                - *Example*: *"I used to hesitate delegating tasks in group projects because I wanted everything perfect. I realized this created bottlenecks, so I adopted Scrum task boards and regular check-ins, which improved team throughput."*

                ## 3. High-Impact Questions to Ask the Interviewer
                - "What does success look like for a new graduate joining this team in the first 90 days?"
                - "How does the engineering team balance shipping new features with addressing technical debt?"
                - "What is the mentorship and code-review culture like for junior engineers here?"

                ## 4. Final Checklist
                - [ ] Prepare 4 versatile STAR stories (leadership, technical obstacle, failure/learning, team conflict)
                - [ ] Research recent company news, engineering blogs, and tech stack
                - [ ] Maintain positive body language, concise answers, and authentic curiosity
                """,
                Url = null,
                CreatedById = createdById,
                UpvoteCount = 0
            },
            new Resource
            {
                Title = "The Muse: 50 Most Common Interview Questions & How to Answer Them",
                Topic = TopicConstants.Hr,
                Format = ResourceFormat.Link,
                Content = null,
                Url = "https://www.themuse.com/advice/interview-questions-and-answers",
                CreatedById = createdById,
                UpvoteCount = 0
            }
        ];
    }
}
