import { useEffect, useRef, useState } from "react";
import { Link, useNavigate, useParams } from "react-router-dom";
import {
  ArrowLeft,
  ArrowSquareOut,
  BookmarkSimple,
  Check,
  CheckCircle,
  Copy,
  FileText,
  Globe,
  Info,
  Lightbulb,
  SpinnerGap,
  Trash,
  Warning,
  WarningCircle,
} from "@phosphor-icons/react";
import { AppShell } from "@/shared/layout/AppShell";
import { Button } from "@/shared/ui/button";
import { Badge } from "@/shared/ui/badge";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/shared/ui/dialog";
import { cn } from "@/shared/lib/utils";
import { useAdminStore } from "@/features/admin/stores/useAdminStore";
import {
  deleteAdminResource,
  fetchResourceById,
  updateReadingProgress,
} from "../api";
import { BookmarkButton, VoteWidget } from "../components";
import {
  formatRelativeTime,
  getTopicColor,
  getTopicDisplayName,
} from "../constants";
import type { ResourceDetail } from "../types";

/**
 * Parses inline markdown tokens (links, code, bold, italic, strikethrough)
 * safely into React nodes without dangerouslySetInnerHTML.
 */
function renderInlineMarkdown(text: string): React.ReactNode {
  const tokenRegex =
    /(\[[^\]]+\]\(https?:\/\/[^\s)]+\)|`[^`]+`|\*\*[^*]+\*\*|\*[^*]+\*|~~[^~]+~~)/g;
  const parts = text.split(tokenRegex);

  return parts.map((part, idx) => {
    if (!part) return null;

    const linkMatch = part.match(/^\[([^\]]+)\]\((https?:\/\/[^\s)]+)\)$/);
    if (linkMatch) {
      return (
        <a
          key={idx}
          href={linkMatch[2]}
          target="_blank"
          rel="noopener noreferrer"
          className="font-medium text-primary underline decoration-primary/40 underline-offset-2 hover:decoration-primary transition-colors"
        >
          {linkMatch[1]}
        </a>
      );
    }

    if (part.startsWith("`") && part.endsWith("`") && part.length > 2) {
      return (
        <code
          key={idx}
          className="rounded-md border border-border/70 bg-muted/80 px-1.5 py-0.5 font-mono text-xs font-medium text-primary"
        >
          {part.slice(1, -1)}
        </code>
      );
    }

    if (part.startsWith("**") && part.endsWith("**") && part.length > 4) {
      return (
        <strong key={idx} className="font-semibold text-foreground">
          {part.slice(2, -2)}
        </strong>
      );
    }

    if (part.startsWith("*") && part.endsWith("*") && part.length > 2) {
      return (
        <em key={idx} className="italic text-foreground/95">
          {part.slice(1, -1)}
        </em>
      );
    }

    if (part.startsWith("~~") && part.endsWith("~~") && part.length > 4) {
      return (
        <del key={idx} className="line-through opacity-70">
          {part.slice(2, -2)}
        </del>
      );
    }

    return <span key={idx}>{part}</span>;
  });
}

/**
 * Fenced code block with syntax styling, language badge, and copy button.
 */
function CodeBlock({ lang, code }: { lang: string; code: string }) {
  const [copied, setCopied] = useState(false);

  const handleCopy = async () => {
    try {
      await navigator.clipboard.writeText(code);
      setCopied(true);
      setTimeout(() => setCopied(false), 2000);
    } catch {
      // Ignore copy error
    }
  };

  return (
    <div className="my-5 overflow-hidden rounded-xl border border-border bg-card shadow-xs">
      <div className="flex items-center justify-between border-b border-border/70 bg-muted/60 px-4 py-2">
        <span className="font-mono text-xs font-semibold uppercase tracking-wider text-muted-foreground">
          {lang || "code"}
        </span>
        <button
          type="button"
          onClick={handleCopy}
          className="inline-flex items-center gap-1.5 rounded-md px-2 py-1 text-xs font-medium text-muted-foreground hover:bg-muted hover:text-foreground transition-colors cursor-pointer"
          title="Copy code"
        >
          {copied ? (
            <>
              <Check weight="bold" className="size-3.5 text-emerald-500" />
              <span className="text-emerald-600 dark:text-emerald-400">
                Copied!
              </span>
            </>
          ) : (
            <>
              <Copy weight="bold" className="size-3.5" />
              <span>Copy</span>
            </>
          )}
        </button>
      </div>
      <pre className="overflow-x-auto p-4 font-mono text-xs md:text-sm leading-relaxed bg-muted/30 text-foreground">
        <code>{code}</code>
      </pre>
    </div>
  );
}

/**
 * Callout box for highlighted notes, tips, warnings, and pro-tips.
 */
type CalloutType = "note" | "tip" | "warning" | "important";

function CalloutCard({
  type,
  title,
  lines,
}: {
  type: CalloutType;
  title: string;
  lines: string[];
}) {
  const config = {
    note: {
      border: "border-sky-500/30",
      bg: "bg-sky-500/10",
      text: "text-sky-700 dark:text-sky-300",
      icon: <Info weight="bold" className="size-4 shrink-0 text-sky-500" />,
    },
    tip: {
      border: "border-emerald-500/30",
      bg: "bg-emerald-500/10",
      text: "text-emerald-700 dark:text-emerald-300",
      icon: (
        <Lightbulb weight="bold" className="size-4 shrink-0 text-emerald-500" />
      ),
    },
    warning: {
      border: "border-amber-500/30",
      bg: "bg-amber-500/10",
      text: "text-amber-800 dark:text-amber-300",
      icon: (
        <Warning weight="bold" className="size-4 shrink-0 text-amber-500" />
      ),
    },
    important: {
      border: "border-purple-500/30",
      bg: "bg-purple-500/10",
      text: "text-purple-700 dark:text-purple-300",
      icon: (
        <BookmarkSimple
          weight="bold"
          className="size-4 shrink-0 text-purple-500"
        />
      ),
    },
  }[type];

  return (
    <div
      className={cn(
        "my-4 rounded-xl border p-4 space-y-2 text-sm",
        config.border,
        config.bg
      )}
    >
      <div className="flex items-center gap-2 font-mono text-xs font-semibold uppercase tracking-wider">
        {config.icon}
        <span className={config.text}>{title}</span>
      </div>
      <div className="space-y-1.5 text-foreground/90 text-sm leading-relaxed pl-6">
        {lines.map((line, idx) => (
          <p key={idx}>{renderInlineMarkdown(line)}</p>
        ))}
      </div>
    </div>
  );
}

/**
 * Full structural markdown renderer for Resource Reader view.
 */
function MarkdownRenderer({ content }: { content: string }) {
  if (!content.trim()) {
    return (
      <p className="text-sm text-muted-foreground italic">
        No content available.
      </p>
    );
  }

  const lines = content.split("\n");
  const elements: React.ReactNode[] = [];
  let i = 0;

  while (i < lines.length) {
    const rawLine = lines[i];

    // Blank lines
    if (!rawLine.trim()) {
      i++;
      continue;
    }

    // Fenced code blocks
    if (rawLine.trim().startsWith("```")) {
      const lang = rawLine.trim().slice(3).trim();
      const codeLines: string[] = [];
      i++;
      while (i < lines.length && !lines[i].trim().startsWith("```")) {
        codeLines.push(lines[i]);
        i++;
      }
      if (i < lines.length) i++; // skip closing ```
      elements.push(
        <CodeBlock
          key={`code-${i}`}
          lang={lang}
          code={codeLines.join("\n")}
        />
      );
      continue;
    }

    // Horizontal rules
    if (/^(---|___|\*\*\*)$/.test(rawLine.trim())) {
      elements.push(
        <hr key={`hr-${i}`} className="my-6 border-border/80" />
      );
      i++;
      continue;
    }

    // Headings
    if (rawLine.startsWith("#### ")) {
      elements.push(
        <h4
          key={`h4-${i}`}
          className="font-serif text-base font-semibold text-foreground mt-5 mb-2"
        >
          {renderInlineMarkdown(rawLine.slice(5))}
        </h4>
      );
      i++;
      continue;
    }
    if (rawLine.startsWith("### ")) {
      elements.push(
        <h3
          key={`h3-${i}`}
          className="font-serif text-lg md:text-xl font-semibold text-foreground mt-6 mb-2"
        >
          {renderInlineMarkdown(rawLine.slice(4))}
        </h3>
      );
      i++;
      continue;
    }
    if (rawLine.startsWith("## ")) {
      elements.push(
        <h2
          key={`h2-${i}`}
          className="font-serif text-xl md:text-2xl font-semibold text-foreground mt-8 mb-3 border-b border-border/60 pb-1.5"
        >
          {renderInlineMarkdown(rawLine.slice(3))}
        </h2>
      );
      i++;
      continue;
    }
    if (rawLine.startsWith("# ")) {
      elements.push(
        <h1
          key={`h1-${i}`}
          className="font-serif text-2xl md:text-3xl font-bold text-foreground mt-9 mb-4 border-b border-border pb-2"
        >
          {renderInlineMarkdown(rawLine.slice(2))}
        </h1>
      );
      i++;
      continue;
    }

    // Blockquotes & Callouts
    if (rawLine.startsWith("> ") || rawLine === ">") {
      const quoteLines: string[] = [];
      while (
        i < lines.length &&
        (lines[i].startsWith("> ") || lines[i] === ">")
      ) {
        quoteLines.push(lines[i].replace(/^>\s?/, ""));
        i++;
      }

      // Check for callout syntax
      const firstLine = quoteLines[0]?.trim() || "";
      const calloutMatch = firstLine.match(
        /^\[!(NOTE|TIP|WARNING|IMPORTANT|CAUTION)\]/i
      );
      const prefixMatch = firstLine.match(
        /^(Note|Tip|Pro Tip|Warning|Caution|Important):/i
      );

      if (calloutMatch) {
        const rawType = calloutMatch[1].toLowerCase();
        const type: CalloutType =
          rawType === "tip"
            ? "tip"
            : rawType === "warning" || rawType === "caution"
              ? "warning"
              : rawType === "important"
                ? "important"
                : "note";
        const title = calloutMatch[1].toUpperCase();
        const remainingLines = quoteLines.slice(1);
        elements.push(
          <CalloutCard
            key={`callout-${i}`}
            type={type}
            title={title}
            lines={remainingLines}
          />
        );
        continue;
      } else if (prefixMatch) {
        const prefix = prefixMatch[1];
        const lowerPrefix = prefix.toLowerCase();
        const type: CalloutType =
          lowerPrefix.includes("tip")
            ? "tip"
            : lowerPrefix.includes("warn") || lowerPrefix.includes("caut")
              ? "warning"
              : lowerPrefix.includes("import")
                ? "important"
                : "note";
        const firstLineBody = firstLine.slice(prefixMatch[0].length).trim();
        const calloutLines = [
          ...(firstLineBody ? [firstLineBody] : []),
          ...quoteLines.slice(1),
        ];
        elements.push(
          <CalloutCard
            key={`callout-prefix-${i}`}
            type={type}
            title={prefix.toUpperCase()}
            lines={calloutLines}
          />
        );
        continue;
      }

      // Standard Blockquote
      elements.push(
        <blockquote
          key={`quote-${i}`}
          className="my-4 border-l-4 border-primary/60 bg-muted/30 px-4 py-2.5 italic text-muted-foreground rounded-r-md text-sm leading-relaxed"
        >
          {quoteLines.map((ql, qIdx) => (
            <p key={qIdx}>{renderInlineMarkdown(ql)}</p>
          ))}
        </blockquote>
      );
      continue;
    }

    // Markdown Table
    if (
      rawLine.trim().startsWith("|") &&
      rawLine.trim().endsWith("|") &&
      i + 1 < lines.length &&
      /^\|?[\s-:]+\|[\s-:|]+$/.test(lines[i + 1].trim())
    ) {
      const headerCells = rawLine
        .split("|")
        .slice(1, -1)
        .map((c) => c.trim());
      i += 2; // skip header and divider lines

      const rows: string[][] = [];
      while (
        i < lines.length &&
        lines[i].trim().startsWith("|") &&
        lines[i].trim().endsWith("|")
      ) {
        const cells = lines[i]
          .split("|")
          .slice(1, -1)
          .map((c) => c.trim());
        rows.push(cells);
        i++;
      }

      elements.push(
        <div
          key={`table-${i}`}
          className="my-5 overflow-x-auto rounded-xl border border-border shadow-xs"
        >
          <table className="w-full border-collapse text-left text-xs md:text-sm">
            <thead className="bg-muted/70 text-foreground font-mono text-xs uppercase tracking-wider">
              <tr>
                {headerCells.map((h, hIdx) => (
                  <th
                    key={hIdx}
                    className="border-b border-border px-4 py-2.5 font-semibold"
                  >
                    {renderInlineMarkdown(h)}
                  </th>
                ))}
              </tr>
            </thead>
            <tbody className="divide-y divide-border/60">
              {rows.map((row, rIdx) => (
                <tr key={rIdx} className="hover:bg-muted/30 transition-colors">
                  {row.map((cell, cIdx) => (
                    <td key={cIdx} className="px-4 py-2.5">
                      {renderInlineMarkdown(cell)}
                    </td>
                  ))}
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      );
      continue;
    }

    // Unordered List (- or *)
    if (/^[-*]\s+/.test(rawLine)) {
      const listItems: string[] = [];
      while (i < lines.length && /^[-*]\s+/.test(lines[i])) {
        listItems.push(lines[i].replace(/^[-*]\s+/, ""));
        i++;
      }
      elements.push(
        <ul
          key={`ul-${i}`}
          className="my-3 list-disc space-y-1.5 pl-6 text-sm text-foreground/90 leading-relaxed"
        >
          {listItems.map((item, idx) => (
            <li key={idx}>{renderInlineMarkdown(item)}</li>
          ))}
        </ul>
      );
      continue;
    }

    // Ordered List (1. )
    if (/^\d+\.\s+/.test(rawLine)) {
      const listItems: string[] = [];
      while (i < lines.length && /^\d+\.\s+/.test(lines[i])) {
        listItems.push(lines[i].replace(/^\d+\.\s+/, ""));
        i++;
      }
      elements.push(
        <ol
          key={`ol-${i}`}
          className="my-3 list-decimal space-y-1.5 pl-6 text-sm text-foreground/90 leading-relaxed"
        >
          {listItems.map((item, idx) => (
            <li key={idx}>{renderInlineMarkdown(item)}</li>
          ))}
        </ol>
      );
      continue;
    }

    // Standard Paragraph
    const paraLines: string[] = [];
    while (
      i < lines.length &&
      lines[i].trim() &&
      !lines[i].trim().startsWith("```") &&
      !lines[i].startsWith("#") &&
      !lines[i].startsWith(">") &&
      !/^[-*]\s+/.test(lines[i]) &&
      !/^\d+\.\s+/.test(lines[i]) &&
      !/^(---|___|\*\*\*)$/.test(lines[i].trim()) &&
      !(lines[i].trim().startsWith("|") && lines[i].trim().endsWith("|"))
    ) {
      paraLines.push(lines[i]);
      i++;
    }

    elements.push(
      <p
        key={`p-${i}`}
        className="my-3 text-sm md:text-base leading-relaxed text-foreground/90"
      >
        {renderInlineMarkdown(paraLines.join(" "))}
      </p>
    );
  }

  return <div className="space-y-1">{elements}</div>;
}

export function ResourceReaderPage() {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();

  const isAdmin = useAdminStore((state) => state.isAuthenticated);

  const [resource, setResource] = useState<ResourceDetail | null>(null);
  const [initialProgress, setInitialProgress] = useState<number>(0);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  // Scroll reading progress percent (0 - 100)
  const [progressPercent, setProgressPercent] = useState(0);

  // Admin delete dialog states
  const [isDeleteDialogOpen, setIsDeleteDialogOpen] = useState(false);
  const [isDeleting, setIsDeleting] = useState(false);
  const [deleteError, setDeleteError] = useState<string | null>(null);

  // Copy link feedback state for link format
  const [copiedLink, setCopiedLink] = useState(false);

  const lastSavedPercentRef = useRef<number | null>(null);
  const numericId = Number(id);
  const isInvalidId = !id || isNaN(numericId);

  // 1. Fetch resource details
  useEffect(() => {
    if (isInvalidId) {
      return;
    }

    let isCancelled = false;

    async function loadResource() {
      setIsLoading(true);
      setError(null);

      try {
        const data = await fetchResourceById(numericId);
        if (!isCancelled) {
          setResource(data);
          const savedProgress = data.myPercentRead ?? 0;
          setInitialProgress(savedProgress);
          lastSavedPercentRef.current = savedProgress;
        }
      } catch (err: unknown) {
        if (!isCancelled) {
          setError(
            err instanceof Error
              ? err.message
              : "Unable to load resource from server."
          );
        }
      } finally {
        if (!isCancelled) {
          setIsLoading(false);
        }
      }
    }

    void loadResource();

    return () => {
      isCancelled = true;
    };
  }, [isInvalidId, numericId]);

  // 2. Track window scroll percentage
  useEffect(() => {
    function handleScroll() {
      const scrollTop = window.scrollY || document.documentElement.scrollTop;
      const scrollHeight = document.documentElement.scrollHeight;
      const clientHeight = document.documentElement.clientHeight;
      const maxScroll = scrollHeight - clientHeight;

      const pct =
        maxScroll > 0
          ? Math.min(100, Math.max(0, Math.round((scrollTop / maxScroll) * 100)))
          : 0;

      setProgressPercent(pct);
    }

    window.addEventListener("scroll", handleScroll, { passive: true });
    handleScroll();

    return () => {
      window.removeEventListener("scroll", handleScroll);
    };
  }, []);

  // 3. Debounce saving progress (1.2s, only when markdown and progress has advanced)
  useEffect(() => {
    if (
      !resource ||
      resource.format !== "markdown" ||
      progressPercent <= 0
    ) {
      return;
    }

    if (lastSavedPercentRef.current === progressPercent) {
      return;
    }

    const timer = setTimeout(async () => {
      try {
        await updateReadingProgress(resource.id, progressPercent);
        lastSavedPercentRef.current = progressPercent;
      } catch {
        // Silently catch background progress updates
      }
    }, 1200);

    return () => clearTimeout(timer);
  }, [progressPercent, resource]);

  // Handle local vote changes
  const handleVoteChange = (count: number, myVote: number | null) => {
    setResource((prev) =>
      prev ? { ...prev, upvoteCount: count, myVote } : null
    );
  };

  // Handle local bookmark changes
  const handleBookmarkChange = (isBookmarked: boolean) => {
    setResource((prev) => (prev ? { ...prev, isBookmarked } : null));
  };

  // Handle URL copy
  const handleCopyLink = async () => {
    if (!resource?.url) return;
    try {
      await navigator.clipboard.writeText(resource.url);
      setCopiedLink(true);
      setTimeout(() => setCopiedLink(false), 2000);
    } catch {
      // Ignore copy error
    }
  };

  // Handle admin deletion
  const handleDeleteResource = async () => {
    if (!resource) return;
    setIsDeleting(true);
    setDeleteError(null);

    try {
      await deleteAdminResource(resource.id);
      setIsDeleteDialogOpen(false);
      navigate("/resources", { replace: true });
    } catch (err: unknown) {
      setDeleteError(
        err instanceof Error
          ? err.message
          : "Failed to delete resource. Please try again."
      );
    } finally {
      setIsDeleting(false);
    }
  };

  // Extract hostname domain for link resources
  const getDomain = (rawUrl?: string | null): string | null => {
    if (!rawUrl) return null;
    try {
      const parsed = new URL(rawUrl);
      return parsed.hostname;
    } catch {
      return null;
    }
  };

  const domain = resource ? getDomain(resource.url) : null;
  const topicColor = resource ? getTopicColor(resource.topic) : null;
  const topicLabel = resource
    ? getTopicDisplayName(resource.topic, "badge")
    : "";

  return (
    <>
      {/* Sticky top reading progress bar */}
      <div
        className="fixed top-0 left-0 right-0 z-50 h-1 bg-primary/20 pointer-events-none"
        aria-hidden="true"
      >
        <div
          className="h-full bg-primary transition-all duration-150 ease-out"
          style={{ width: `${progressPercent}%` }}
        />
      </div>

      <AppShell className="max-w-4xl py-10 space-y-8">
        {/* Top Navigation & Back Link */}
        <div className="flex items-center justify-between">
          <Button
            variant="ghost"
            size="sm"
            asChild
            className="-ml-2.5 gap-1.5 text-muted-foreground hover:text-foreground"
          >
            <Link to="/resources">
              <ArrowLeft weight="bold" className="size-4" />
              <span>Back to Resources</span>
            </Link>
          </Button>

          {/* Admin Delete Action */}
          {isAdmin && resource && (
            <Button
              variant="outline"
              size="sm"
              onClick={() => setIsDeleteDialogOpen(true)}
              className="text-destructive border-destructive/30 hover:bg-destructive/10 hover:border-destructive/60 cursor-pointer gap-1.5"
            >
              <Trash weight="bold" className="size-4" />
              <span>Delete Resource</span>
            </Button>
          )}
        </div>

        {/* Loading State */}
        {!isInvalidId && isLoading ? (
          <div className="flex flex-col items-center justify-center py-28 text-muted-foreground space-y-3">
            <SpinnerGap
              weight="bold"
              className="size-8 animate-spin text-primary"
            />
            <p className="text-sm">Loading resource...</p>
          </div>
        ) : isInvalidId || error || !resource ? (
          /* Error or 404 State */
          <div className="rounded-2xl border border-destructive/20 bg-destructive/10 p-8 text-center space-y-4">
            <div className="mx-auto flex size-12 items-center justify-center rounded-full bg-destructive/15 text-destructive">
              <WarningCircle weight="bold" className="size-6" />
            </div>
            <div className="space-y-1">
              <h2 className="font-serif text-2xl font-medium text-foreground">
                Resource Not Found
              </h2>
              <p className="text-sm text-muted-foreground max-w-md mx-auto">
                {isInvalidId
                  ? "Invalid resource identifier."
                  : error ||
                    "The requested study resource could not be found or has been removed."}
              </p>
            </div>
            <div className="pt-2">
              <Button asChild>
                <Link to="/resources" className="gap-2">
                  <ArrowLeft weight="bold" className="size-4" />
                  <span>Back to Resources</span>
                </Link>
              </Button>
            </div>
          </div>
        ) : (
          /* Resource Detail Body */
          <div className="space-y-8">
            {/* Metadata Header */}
            <div className="space-y-4 border-b border-border/70 pb-6">
              {/* Badges row */}
              <div className="flex flex-wrap items-center gap-2">
                {topicColor && (
                  <span
                    className={cn(
                      "rounded-full px-2.5 py-0.5 font-mono text-xs font-medium border",
                      topicColor.bg,
                      topicColor.text,
                      topicColor.border
                    )}
                  >
                    {topicLabel}
                  </span>
                )}

                {resource.format === "markdown" ? (
                  <span className="inline-flex items-center gap-1 rounded-full border border-border/70 bg-muted/50 px-2.5 py-0.5 font-mono text-xs text-muted-foreground">
                    <FileText weight="bold" className="size-3.5" />
                    <span>Study Notes</span>
                  </span>
                ) : (
                  <span className="inline-flex items-center gap-1 rounded-full border border-border/70 bg-muted/50 px-2.5 py-0.5 font-mono text-xs text-muted-foreground">
                    <ArrowSquareOut weight="bold" className="size-3.5" />
                    <span>External Link</span>
                  </span>
                )}

                {/* Live reading progress indicator pill */}
                {resource.format === "markdown" && progressPercent > 0 && (
                  <Badge
                    variant="outline"
                    className="border-primary/30 bg-primary/10 text-primary font-mono text-xs"
                  >
                    {progressPercent}% read
                  </Badge>
                )}
              </div>

              {/* Title */}
              <h1 className="font-serif text-3xl md:text-4xl lg:text-5xl font-normal tracking-tight text-foreground leading-tight">
                {resource.title}
              </h1>

              {/* Author, timestamp & interaction controls */}
              <div className="flex flex-wrap items-center justify-between gap-4 pt-1">
                <div className="flex items-center gap-2 text-sm text-muted-foreground">
                  <span>by</span>
                  <span className="font-medium text-foreground">
                    @{resource.authorNickname || "anonymous"}
                  </span>
                  <span>•</span>
                  <span title={resource.createdAt}>
                    {formatRelativeTime(resource.createdAt)}
                  </span>
                </div>

                <div className="flex items-center gap-2">
                  <BookmarkButton
                    resourceId={resource.id}
                    initialBookmarked={resource.isBookmarked}
                    onChange={handleBookmarkChange}
                  />
                  <VoteWidget
                    resourceId={resource.id}
                    initialCount={resource.upvoteCount}
                    initialVote={resource.myVote}
                    onChange={handleVoteChange}
                  />
                </div>
              </div>
            </div>

            {/* Resumed Progress Banner */}
            {resource.format === "markdown" && initialProgress > 0 && (
              <div className="flex items-center gap-2.5 rounded-xl border border-emerald-500/30 bg-emerald-500/10 px-4 py-2.5 text-xs text-emerald-800 dark:text-emerald-300">
                <CheckCircle weight="fill" className="size-4 shrink-0 text-emerald-500" />
                <span>
                  Resumed at <strong className="font-semibold">{initialProgress}% read</strong> from your last session.
                </span>
              </div>
            )}

            {/* Main Content Area */}
            {resource.format === "markdown" ? (
              <div className="prose-content pt-2">
                <MarkdownRenderer content={resource.content || ""} />
              </div>
            ) : (
              /* External Link Launch Card */
              <div className="rounded-2xl border border-border/80 bg-card p-6 md:p-8 shadow-xs space-y-6">
                <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
                  <div className="flex items-center gap-3">
                    {domain ? (
                      <img
                        src={`https://www.google.com/s2/favicons?domain=${domain}&sz=64`}
                        alt=""
                        className="size-9 rounded-md border border-border/60 bg-muted p-1"
                        onError={(e) => {
                          (e.currentTarget as HTMLElement).style.display =
                            "none";
                        }}
                      />
                    ) : (
                      <div className="flex size-9 items-center justify-center rounded-md border border-border/60 bg-muted text-primary">
                        <Globe weight="bold" className="size-5" />
                      </div>
                    )}
                    <div>
                      <p className="font-mono text-xs uppercase tracking-wider text-muted-foreground">
                        External Reference Guide
                      </p>
                      <p className="font-serif text-lg font-medium text-foreground">
                        {domain || "External Website"}
                      </p>
                    </div>
                  </div>

                  {domain && (
                    <Badge
                      variant="secondary"
                      className="self-start sm:self-auto font-mono text-xs px-2.5 py-1 gap-1"
                    >
                      <ArrowSquareOut weight="bold" className="size-3.5" />
                      <span>{domain}</span>
                    </Badge>
                  )}
                </div>

                {/* Full URL Bar */}
                <div className="flex items-center justify-between gap-3 rounded-xl border border-border/70 bg-muted/40 p-3.5">
                  <span className="font-mono text-xs text-foreground/90 truncate select-all">
                    {resource.url}
                  </span>
                  <button
                    type="button"
                    onClick={handleCopyLink}
                    className="inline-flex items-center gap-1 shrink-0 rounded-md px-2.5 py-1 text-xs font-sans font-medium text-muted-foreground hover:bg-muted hover:text-foreground transition-colors cursor-pointer"
                    title="Copy full link"
                  >
                    {copiedLink ? (
                      <>
                        <Check
                          weight="bold"
                          className="size-3.5 text-emerald-500"
                        />
                        <span className="text-emerald-600 dark:text-emerald-400">
                          Copied!
                        </span>
                      </>
                    ) : (
                      <>
                        <Copy weight="bold" className="size-3.5" />
                        <span>Copy URL</span>
                      </>
                    )}
                  </button>
                </div>

                {/* Action Buttons */}
                <div className="flex flex-wrap items-center gap-3 pt-2">
                  <Button size="lg" asChild className="gap-2 cursor-pointer">
                    <a
                      href={resource.url || "#"}
                      target="_blank"
                      rel="noopener noreferrer"
                    >
                      <ArrowSquareOut weight="bold" className="size-5" />
                      <span>Open External Guide</span>
                    </a>
                  </Button>

                  <Button
                    variant="outline"
                    size="lg"
                    onClick={handleCopyLink}
                    className="gap-2 cursor-pointer"
                  >
                    {copiedLink ? (
                      <>
                        <Check
                          weight="bold"
                          className="size-4 text-emerald-500"
                        />
                        <span>Link Copied</span>
                      </>
                    ) : (
                      <>
                        <Copy weight="bold" className="size-4" />
                        <span>Copy Link</span>
                      </>
                    )}
                  </Button>
                </div>
              </div>
            )}
          </div>
        )}

        {/* Admin Deletion Confirmation Dialog */}
        <Dialog
          open={isDeleteDialogOpen}
          onOpenChange={(open) => {
            if (!open && !isDeleting) {
              setIsDeleteDialogOpen(false);
              setDeleteError(null);
            }
          }}
        >
          <DialogContent>
            <DialogHeader>
              <DialogTitle className="font-serif text-2xl font-normal text-destructive">
                Delete Resource
              </DialogTitle>
              <DialogDescription>
                Are you sure you want to delete &ldquo;{resource?.title}&rdquo;?
                This action is permanent and cannot be undone.
              </DialogDescription>
            </DialogHeader>

            {deleteError && (
              <div className="rounded-lg border border-destructive/20 bg-destructive/10 p-3 text-xs text-destructive">
                {deleteError}
              </div>
            )}

            <DialogFooter className="gap-2 sm:gap-0">
              <Button
                variant="outline"
                disabled={isDeleting}
                onClick={() => setIsDeleteDialogOpen(false)}
              >
                Cancel
              </Button>
              <Button
                variant="destructive"
                disabled={isDeleting}
                onClick={handleDeleteResource}
                className="gap-1.5"
              >
                {isDeleting ? (
                  <>
                    <SpinnerGap
                      weight="bold"
                      className="size-4 animate-spin"
                    />
                    <span>Deleting...</span>
                  </>
                ) : (
                  <>
                    <Trash weight="bold" className="size-4" />
                    <span>Delete Resource</span>
                  </>
                )}
              </Button>
            </DialogFooter>
          </DialogContent>
        </Dialog>
      </AppShell>
    </>
  );
}
