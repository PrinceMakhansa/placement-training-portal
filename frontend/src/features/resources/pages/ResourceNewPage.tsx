import { useState, type FormEvent } from "react";
import { Link, useNavigate } from "react-router-dom";
import {
  ArrowLeft,
  FileText,
  ArrowSquareOut,
  Eye,
  PencilSimple,
  SpinnerGap,
  CheckCircle,
  WarningCircle,
  Books,
} from "@phosphor-icons/react";
import { AppShell } from "@/shared/layout/AppShell";
import { Button } from "@/shared/ui/button";
import { Input } from "@/shared/ui/input";
import { Label } from "@/shared/ui/label";
import { Badge } from "@/shared/ui/badge";
import { useSessionStore } from "@/features/session/stores/useSessionStore";
import { toApiError } from "@/shared/api/errors";
import { cn } from "@/shared/lib/utils";
import { createResource } from "../api";
import { RESOURCE_TOPIC_OPTIONS, getTopicColor } from "../constants";
import type { ResourceFormat, ResourceTopic } from "../types";

/**
 * Parses inline markdown tokens: links [label](url), inline code `code`, bold **text**,
 * italic *text*, and strikethrough ~~text~~ without requiring unsafe HTML injection.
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
          className="font-medium text-primary underline decoration-primary/40 underline-offset-2 hover:decoration-primary"
        >
          {linkMatch[1]}
        </a>
      );
    }

    if (part.startsWith("`") && part.endsWith("`") && part.length > 2) {
      return (
        <code
          key={idx}
          className="rounded-md border border-border/60 bg-muted px-1.5 py-0.5 font-mono text-xs font-medium text-primary"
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
        <em key={idx} className="italic">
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
 * Live Markdown Preview component rendering structural elements (headings, code blocks,
 * blockquotes, ordered/unordered lists, paragraphs, horizontal rules).
 */
function MarkdownPreview({ content }: { content: string }) {
  if (!content.trim()) {
    return (
      <div className="flex flex-col items-center justify-center rounded-xl border border-dashed border-border/80 bg-card/40 py-20 text-center text-muted-foreground">
        <Eye weight="bold" className="size-8 mb-2 opacity-50 text-muted-foreground" />
        <p className="text-sm font-medium text-foreground">Nothing to preview yet</p>
        <p className="mt-1 max-w-xs text-xs text-muted-foreground">
          Switch to the Write tab and start writing your study note with markdown syntax.
        </p>
      </div>
    );
  }

  const lines = content.split("\n");
  const blocks: React.ReactNode[] = [];
  let i = 0;

  while (i < lines.length) {
    const line = lines[i];

    // Fenced code blocks
    if (line.trim().startsWith("```")) {
      const lang = line.trim().slice(3).trim();
      const codeLines: string[] = [];
      i++;
      while (i < lines.length && !lines[i].trim().startsWith("```")) {
        codeLines.push(lines[i]);
        i++;
      }
      if (i < lines.length) i++; // skip closing ```
      blocks.push(
        <div
          key={`code-${i}`}
          className="my-3 overflow-hidden rounded-lg border border-border bg-muted/60 text-foreground"
        >
          {lang && (
            <div className="border-b border-border/60 bg-muted/90 px-3 py-1 font-mono text-[11px] uppercase tracking-wider text-muted-foreground">
              {lang}
            </div>
          )}
          <pre className="overflow-x-auto p-3.5 font-mono text-xs leading-relaxed">
            <code>{codeLines.join("\n")}</code>
          </pre>
        </div>
      );
      continue;
    }

    // Blank lines
    if (!line.trim()) {
      i++;
      continue;
    }

    // Horizontal Rule
    if (/^(---|___|\*\*\*)$/.test(line.trim())) {
      blocks.push(<hr key={`hr-${i}`} className="my-4 border-border" />);
      i++;
      continue;
    }

    // Headings
    if (line.startsWith("#### ")) {
      blocks.push(
        <h4
          key={`h4-${i}`}
          className="font-serif text-base font-semibold text-foreground mt-4 mb-2"
        >
          {renderInlineMarkdown(line.slice(5))}
        </h4>
      );
      i++;
      continue;
    }
    if (line.startsWith("### ")) {
      blocks.push(
        <h3
          key={`h3-${i}`}
          className="font-serif text-lg font-semibold text-foreground mt-5 mb-2"
        >
          {renderInlineMarkdown(line.slice(4))}
        </h3>
      );
      i++;
      continue;
    }
    if (line.startsWith("## ")) {
      blocks.push(
        <h2
          key={`h2-${i}`}
          className="font-serif text-xl font-semibold text-foreground mt-6 mb-2 border-b border-border/60 pb-1"
        >
          {renderInlineMarkdown(line.slice(3))}
        </h2>
      );
      i++;
      continue;
    }
    if (line.startsWith("# ")) {
      blocks.push(
        <h1
          key={`h1-${i}`}
          className="font-serif text-2xl font-bold text-foreground mt-6 mb-3 border-b border-border pb-1.5"
        >
          {renderInlineMarkdown(line.slice(2))}
        </h1>
      );
      i++;
      continue;
    }

    // Blockquote
    if (line.startsWith("> ") || line === ">") {
      const quoteLines: string[] = [];
      while (i < lines.length && (lines[i].startsWith("> ") || lines[i] === ">")) {
        quoteLines.push(lines[i].replace(/^>\s?/, ""));
        i++;
      }
      blocks.push(
        <blockquote
          key={`quote-${i}`}
          className="my-3 border-l-4 border-primary/60 bg-muted/30 px-4 py-2 italic text-muted-foreground rounded-r-md text-sm"
        >
          {quoteLines.map((ql, qIdx) => (
            <p key={qIdx}>{renderInlineMarkdown(ql)}</p>
          ))}
        </blockquote>
      );
      continue;
    }

    // Unordered List (- or *)
    if (/^[-*]\s+/.test(line)) {
      const listItems: string[] = [];
      while (i < lines.length && /^[-*]\s+/.test(lines[i])) {
        listItems.push(lines[i].replace(/^[-*]\s+/, ""));
        i++;
      }
      blocks.push(
        <ul
          key={`ul-${i}`}
          className="my-2.5 list-disc space-y-1.5 pl-5 text-sm text-foreground/90"
        >
          {listItems.map((item, idx) => (
            <li key={idx} className="leading-relaxed">
              {renderInlineMarkdown(item)}
            </li>
          ))}
        </ul>
      );
      continue;
    }

    // Ordered List (1. )
    if (/^\d+\.\s+/.test(line)) {
      const listItems: string[] = [];
      while (i < lines.length && /^\d+\.\s+/.test(lines[i])) {
        listItems.push(lines[i].replace(/^\d+\.\s+/, ""));
        i++;
      }
      blocks.push(
        <ol
          key={`ol-${i}`}
          className="my-2.5 list-decimal space-y-1.5 pl-5 text-sm text-foreground/90"
        >
          {listItems.map((item, idx) => (
            <li key={idx} className="leading-relaxed">
              {renderInlineMarkdown(item)}
            </li>
          ))}
        </ol>
      );
      continue;
    }

    // Paragraph
    const paraLines: string[] = [];
    while (
      i < lines.length &&
      lines[i].trim() &&
      !lines[i].trim().startsWith("```") &&
      !lines[i].startsWith("#") &&
      !lines[i].startsWith(">") &&
      !/^[-*]\s+/.test(lines[i]) &&
      !/^\d+\.\s+/.test(lines[i]) &&
      !/^(---|___|\*\*\*)$/.test(lines[i].trim())
    ) {
      paraLines.push(lines[i]);
      i++;
    }
    blocks.push(
      <p key={`p-${i}`} className="my-2 text-sm leading-relaxed text-foreground/90">
        {renderInlineMarkdown(paraLines.join(" "))}
      </p>
    );
  }

  return <div className="space-y-1 text-sm">{blocks}</div>;
}

export function ResourceNewPage() {
  const navigate = useNavigate();

  const token = useSessionStore((state) => state.token);
  const openModal = useSessionStore((state) => state.openModal);

  // Form states
  const [format, setFormat] = useState<ResourceFormat>("markdown");
  const [title, setTitle] = useState("");
  const [topic, setTopic] = useState<ResourceTopic | "">("");
  const [content, setContent] = useState("");
  const [url, setUrl] = useState("");
  const [markdownTab, setMarkdownTab] = useState<"write" | "preview">("write");

  // UI status states
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [submitError, setSubmitError] = useState<string | null>(null);
  const [fieldErrors, setFieldErrors] = useState<{
    title?: string;
    topic?: string;
    content?: string;
    url?: string;
  }>({});

  // Helper to extract hostname for live URL badge
  function extractHostname(rawUrl: string): string | null {
    try {
      const trimmed = rawUrl.trim();
      if (!trimmed) return null;
      const parsed = new URL(trimmed);
      if (parsed.protocol === "http:" || parsed.protocol === "https:") {
        return parsed.hostname;
      }
      return null;
    } catch {
      return null;
    }
  }

  const detectedDomain = extractHostname(url);

  // Validation
  function validate(): boolean {
    const errors: {
      title?: string;
      topic?: string;
      content?: string;
      url?: string;
    } = {};

    const trimmedTitle = title.trim();
    if (!trimmedTitle) {
      errors.title = "Title is required.";
    } else if (trimmedTitle.length > 200) {
      errors.title = "Title must not exceed 200 characters.";
    }

    if (!topic) {
      errors.topic = "Please select a topic.";
    }

    if (format === "markdown") {
      const trimmedContent = content.trim();
      if (!trimmedContent) {
        errors.content = "Note content is required.";
      } else if (trimmedContent.length < 10) {
        errors.content = "Note content must be at least 10 characters long.";
      }
    } else {
      const trimmedUrl = url.trim();
      if (!trimmedUrl) {
        errors.url = "URL is required for external link resources.";
      } else {
        try {
          const parsed = new URL(trimmedUrl);
          if (parsed.protocol !== "http:" && parsed.protocol !== "https:") {
            errors.url = "URL must start with http:// or https://.";
          }
        } catch {
          errors.url = "Please enter a valid URL (e.g. https://example.com).";
        }
      }
    }

    setFieldErrors(errors);
    return Object.keys(errors).length === 0;
  }

  async function handleSubmit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    setSubmitError(null);

    if (!token) {
      setSubmitError("A nickname session is required to share resources.");
      openModal();
      return;
    }

    if (!validate()) {
      return;
    }

    setIsSubmitting(true);

    try {
      const created = await createResource({
        title: title.trim(),
        topic,
        format,
        content: format === "markdown" ? content.trim() : null,
        url: format === "link" ? url.trim() : null,
      });

      // Redirect to newly created resource or catalog
      navigate(`/resources/${created.id}`);
    } catch (err: unknown) {
      const apiError = toApiError(err);
      setSubmitError(apiError.message || "Failed to publish resource. Please try again.");
    } finally {
      setIsSubmitting(false);
    }
  }

  return (
    <AppShell className="max-w-4xl py-10 space-y-8">
      {/* Top Navigation & Header */}
      <div className="space-y-4">
        <div>
          <Button variant="ghost" size="sm" asChild className="-ml-2.5 mb-2 gap-1.5 text-muted-foreground hover:text-foreground">
            <Link to="/resources">
              <ArrowLeft weight="bold" className="size-4" />
              <span>Back to Resources</span>
            </Link>
          </Button>
        </div>

        <div className="space-y-1.5">
          <div className="flex items-center gap-2 font-mono text-xs uppercase tracking-[0.14em] text-muted-foreground">
            <Books weight="bold" className="size-4 text-primary" />
            <span>Resource Library</span>
          </div>
          <h1 className="font-serif text-3xl md:text-4xl font-normal tracking-tight text-foreground">
            Share Study Material
          </h1>
          <p className="text-sm md:text-base text-muted-foreground max-w-2xl">
            Contribute high-quality notes, cheat sheets, or external guides to help students ace their placements.
          </p>
        </div>
      </div>

      {/* Anonymous Session Warning */}
      {!token && (
        <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3 rounded-xl border border-amber-500/20 bg-amber-500/10 p-4 text-amber-900 dark:text-amber-200">
          <div className="flex items-start sm:items-center gap-2.5">
            <WarningCircle weight="fill" className="size-5 shrink-0 text-amber-500" />
            <p className="text-xs sm:text-sm">
              You are browsing anonymously. Set your nickname so your contribution is credited to you.
            </p>
          </div>
          <Button
            type="button"
            variant="outline"
            size="sm"
            onClick={openModal}
            className="shrink-0 text-xs border-amber-500/30 bg-background/50 hover:bg-background cursor-pointer"
          >
            Set Nickname
          </Button>
        </div>
      )}

      {/* Global Error Banner */}
      {submitError && (
        <div className="flex items-start gap-2.5 rounded-xl border border-destructive/20 bg-destructive/10 p-4 text-destructive">
          <WarningCircle weight="bold" className="size-5 shrink-0 mt-0.5" />
          <div className="space-y-0.5 text-sm">
            <p className="font-medium">Failed to publish resource</p>
            <p className="text-xs opacity-90">{submitError}</p>
          </div>
        </div>
      )}

      {/* Creation Form */}
      <form onSubmit={handleSubmit} className="space-y-8">
        {/* Format Selector Cards */}
        <div className="space-y-3">
          <Label className="text-xs font-mono uppercase tracking-wider text-muted-foreground">
            Choose Resource Format
          </Label>
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3.5">
            <button
              type="button"
              onClick={() => {
                setFormat("markdown");
                setFieldErrors((prev) => ({ ...prev, url: undefined }));
              }}
              className={cn(
                "flex items-start gap-3.5 rounded-xl border p-4 text-left transition-all cursor-pointer",
                format === "markdown"
                  ? "border-primary bg-primary/5 ring-1 ring-primary shadow-xs"
                  : "border-border bg-card/60 hover:bg-muted/40 hover:border-border/80"
              )}
            >
              <div
                className={cn(
                  "flex size-10 items-center justify-center rounded-lg shrink-0",
                  format === "markdown"
                    ? "bg-primary text-primary-foreground"
                    : "bg-muted text-muted-foreground"
                )}
              >
                <FileText weight="bold" className="size-5" />
              </div>
              <div className="space-y-1">
                <div className="flex items-center gap-1.5 font-medium text-sm text-foreground">
                  <span>Study Note (Markdown)</span>
                  {format === "markdown" && (
                    <CheckCircle weight="fill" className="size-4 text-primary" />
                  )}
                </div>
                <p className="text-xs text-muted-foreground leading-relaxed">
                  Write comprehensive notes, formulas, cheat sheets, and code snippets with live preview.
                </p>
              </div>
            </button>

            <button
              type="button"
              onClick={() => {
                setFormat("link");
                setFieldErrors((prev) => ({ ...prev, content: undefined }));
              }}
              className={cn(
                "flex items-start gap-3.5 rounded-xl border p-4 text-left transition-all cursor-pointer",
                format === "link"
                  ? "border-primary bg-primary/5 ring-1 ring-primary shadow-xs"
                  : "border-border bg-card/60 hover:bg-muted/40 hover:border-border/80"
              )}
            >
              <div
                className={cn(
                  "flex size-10 items-center justify-center rounded-lg shrink-0",
                  format === "link"
                    ? "bg-primary text-primary-foreground"
                    : "bg-muted text-muted-foreground"
                )}
              >
                <ArrowSquareOut weight="bold" className="size-5" />
              </div>
              <div className="space-y-1">
                <div className="flex items-center gap-1.5 font-medium text-sm text-foreground">
                  <span>External Link</span>
                  {format === "link" && (
                    <CheckCircle weight="fill" className="size-4 text-primary" />
                  )}
                </div>
                <p className="text-xs text-muted-foreground leading-relaxed">
                  Curate authoritative documentation, GitHub repos, video playlists, or articles.
                </p>
              </div>
            </button>
          </div>
        </div>

        {/* Common Field: Topic Selector */}
        <div className="space-y-2.5">
          <div className="flex items-center justify-between">
            <Label className="text-xs font-mono uppercase tracking-wider text-muted-foreground">
              Topic Category *
            </Label>
            {fieldErrors.topic && (
              <span className="text-xs text-destructive">{fieldErrors.topic}</span>
            )}
          </div>
          <div className="flex flex-wrap gap-2">
            {RESOURCE_TOPIC_OPTIONS.map((opt) => {
              const isSelected = topic === opt.value;
              const color = getTopicColor(opt.value);
              return (
                <button
                  key={opt.value}
                  type="button"
                  onClick={() => {
                    setTopic(opt.value);
                    setFieldErrors((prev) => ({ ...prev, topic: undefined }));
                  }}
                  className={cn(
                    "flex items-center gap-1.5 rounded-full px-3.5 py-1.5 text-xs font-medium transition-all cursor-pointer border",
                    isSelected
                      ? cn(
                          color.bg,
                          color.text,
                          color.border,
                          "ring-2 ring-primary/40 shadow-xs"
                        )
                      : "border-border bg-card/50 text-muted-foreground hover:bg-muted hover:text-foreground"
                  )}
                >
                  {isSelected && (
                    <CheckCircle weight="fill" className="size-3.5 text-primary" />
                  )}
                  <span>{opt.label}</span>
                  <span className="text-[11px] opacity-70">· {opt.fullLabel}</span>
                </button>
              );
            })}
          </div>
        </div>

        {/* Common Field: Title */}
        <div className="space-y-2">
          <div className="flex items-center justify-between">
            <Label htmlFor="resource-title" className="text-xs font-mono uppercase tracking-wider text-muted-foreground">
              Title *
            </Label>
            <span
              className={cn(
                "font-mono text-xs",
                title.length > 200 ? "text-destructive font-semibold" : "text-muted-foreground"
              )}
            >
              {title.length}/200
            </span>
          </div>
          <Input
            id="resource-title"
            type="text"
            placeholder={
              format === "markdown"
                ? "e.g., Dynamic Programming: 0/1 Knapsack Pattern & Variations"
                : "e.g., System Design Primer by Donne Martin (GitHub)"
            }
            maxLength={200}
            value={title}
            onChange={(e) => {
              setTitle(e.target.value);
              if (fieldErrors.title) {
                setFieldErrors((prev) => ({ ...prev, title: undefined }));
              }
            }}
            className={cn(
              "bg-background text-base md:text-sm",
              fieldErrors.title && "border-destructive focus-visible:ring-destructive/30"
            )}
          />
          {fieldErrors.title && (
            <p className="text-xs text-destructive">{fieldErrors.title}</p>
          )}
        </div>

        {/* Format Specific Fields */}
        {format === "markdown" ? (
          <div className="space-y-3">
            <div className="flex items-center justify-between">
              <Label className="text-xs font-mono uppercase tracking-wider text-muted-foreground">
                Study Note Content (Markdown) *
              </Label>
              {/* Tab Switcher */}
              <div className="flex items-center rounded-lg border border-border bg-muted/50 p-0.5">
                <button
                  type="button"
                  onClick={() => setMarkdownTab("write")}
                  className={cn(
                    "flex items-center gap-1.5 rounded-md px-2.5 py-1 text-xs font-medium transition-all cursor-pointer",
                    markdownTab === "write"
                      ? "bg-background text-foreground shadow-xs"
                      : "text-muted-foreground hover:text-foreground"
                  )}
                >
                  <PencilSimple weight="bold" className="size-3.5" />
                  <span>Write</span>
                </button>
                <button
                  type="button"
                  onClick={() => setMarkdownTab("preview")}
                  className={cn(
                    "flex items-center gap-1.5 rounded-md px-2.5 py-1 text-xs font-medium transition-all cursor-pointer",
                    markdownTab === "preview"
                      ? "bg-background text-foreground shadow-xs"
                      : "text-muted-foreground hover:text-foreground"
                  )}
                >
                  <Eye weight="bold" className="size-3.5" />
                  <span>Live Preview</span>
                </button>
              </div>
            </div>

            {markdownTab === "write" ? (
              <div className="space-y-2">
                <textarea
                  id="resource-content"
                  rows={14}
                  value={content}
                  onChange={(e) => {
                    setContent(e.target.value);
                    if (fieldErrors.content) {
                      setFieldErrors((prev) => ({ ...prev, content: undefined }));
                    }
                  }}
                  placeholder={`# Overview\nBrief description of the topic...\n\n## Core Concepts\n- Concept 1 with **bold** text\n- Concept 2 with \`inline_code\`\n\n### Code Snippet\n\`\`\`python\ndef example():\n    return "Ready for placements"\n\`\`\`\n\n> Pro Tip: Keep complexity within optimal bounds!`}
                  className={cn(
                    "w-full rounded-xl border border-input bg-background p-4 font-mono text-sm leading-relaxed shadow-xs outline-none transition-[border-color,box-shadow]",
                    "focus-visible:border-ring focus-visible:ring-[3px] focus-visible:ring-ring/50",
                    fieldErrors.content && "border-destructive focus-visible:ring-destructive/30"
                  )}
                />
                <div className="flex items-center justify-between text-xs text-muted-foreground font-mono">
                  <span>Supports headings, lists, code blocks, blockquotes, and links</span>
                  <span className={cn(content.trim().length < 10 && content.length > 0 && "text-amber-500 font-medium")}>
                    {content.length} characters (min 10)
                  </span>
                </div>
              </div>
            ) : (
              <div className="rounded-xl border border-border bg-card/40 p-6 min-h-[360px]">
                <MarkdownPreview content={content} />
              </div>
            )}

            {fieldErrors.content && (
              <p className="text-xs text-destructive">{fieldErrors.content}</p>
            )}
          </div>
        ) : (
          <div className="space-y-3">
            <div className="space-y-2">
              <Label htmlFor="resource-url" className="text-xs font-mono uppercase tracking-wider text-muted-foreground">
                Resource URL *
              </Label>
              <Input
                id="resource-url"
                type="url"
                placeholder="https://github.com/example/placement-notes"
                value={url}
                onChange={(e) => {
                  setUrl(e.target.value);
                  if (fieldErrors.url) {
                    setFieldErrors((prev) => ({ ...prev, url: undefined }));
                  }
                }}
                className={cn(
                  "bg-background font-mono text-sm",
                  fieldErrors.url && "border-destructive focus-visible:ring-destructive/30"
                )}
              />
              {fieldErrors.url && (
                <p className="text-xs text-destructive">{fieldErrors.url}</p>
              )}
            </div>

            {/* Live Domain Badge Preview */}
            {detectedDomain ? (
              <div className="flex items-center justify-between rounded-xl border border-border bg-card/60 p-3.5 shadow-xs">
                <div className="flex items-center gap-2.5 min-w-0">
                  <Badge variant="secondary" className="gap-1 font-mono text-xs px-2 py-0.5">
                    <ArrowSquareOut weight="bold" className="size-3" />
                    <span>{detectedDomain}</span>
                  </Badge>
                  <span className="text-xs text-muted-foreground truncate font-mono">
                    {url.trim()}
                  </span>
                </div>
                <a
                  href={url.trim()}
                  target="_blank"
                  rel="noopener noreferrer"
                  className="flex items-center gap-1 text-xs font-medium text-primary hover:underline shrink-0 ml-2"
                >
                  <span>Test Link</span>
                  <ArrowSquareOut weight="bold" className="size-3" />
                </a>
              </div>
            ) : url.trim().length > 0 && !fieldErrors.url ? (
              <p className="text-xs text-muted-foreground">
                Enter a complete URL including http:// or https:// to verify the destination domain.
              </p>
            ) : null}
          </div>
        )}

        {/* Actions Toolbar */}
        <div className="flex items-center justify-end gap-3 pt-4 border-t border-border">
          <Button variant="outline" type="button" asChild>
            <Link to="/resources">Cancel</Link>
          </Button>
          <Button
            type="submit"
            disabled={isSubmitting}
            className="min-w-[140px] gap-2 cursor-pointer"
          >
            {isSubmitting ? (
              <>
                <SpinnerGap weight="bold" className="size-4 animate-spin" />
                <span>Publishing...</span>
              </>
            ) : (
              <>
                <CheckCircle weight="bold" className="size-4" />
                <span>Publish Resource</span>
              </>
            )}
          </Button>
        </div>
      </form>
    </AppShell>
  );
}
