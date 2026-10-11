import { Link } from "react-router-dom";
import { FileText, ArrowSquareOut } from "@phosphor-icons/react";
import { Badge } from "@/shared/ui/badge";
import { Card, CardContent, CardHeader } from "@/shared/ui/card";
import { cn } from "@/shared/lib/utils";
import { VoteWidget } from "./VoteWidget";
import { BookmarkButton } from "./BookmarkButton";
import {
  getTopicColor,
  getTopicDisplayName,
  formatRelativeTime,
} from "../constants";
import type { ResourceSummary } from "../types";

export type ResourceCardProps = {
  resource: ResourceSummary;
  onVoteChange?: (
    resourceId: number,
    count: number,
    myVote: number | null
  ) => void;
  onBookmarkChange?: (resourceId: number, bookmarked: boolean) => void;
  className?: string;
};

export function ResourceCard({
  resource,
  onVoteChange,
  onBookmarkChange,
  className,
}: ResourceCardProps) {
  const topicColor = getTopicColor(resource.topic);
  const topicLabel = getTopicDisplayName(resource.topic, "badge");

  const isMarkdown = resource.format === "markdown";
  const hasExternalUrl = Boolean(resource.url);

  return (
    <Card
      className={cn(
        "group flex flex-col justify-between transition-all duration-200 hover:border-foreground/20 hover:shadow-sm bg-card",
        className
      )}
    >
      <CardHeader className="space-y-3 pb-3">
        <div className="flex items-start justify-between gap-2">
          <div className="flex flex-wrap items-center gap-1.5">
            {/* Topic pill */}
            <span
              className={cn(
                "rounded-full px-2.5 py-0.5 font-mono text-[11px] font-medium tracking-[0.02em] border",
                topicColor.bg,
                topicColor.text,
                topicColor.border
              )}
            >
              {topicLabel}
            </span>

            {/* Format indicator */}
            {isMarkdown ? (
              <span className="inline-flex items-center gap-1 rounded-full border border-border/60 bg-muted/40 px-2 py-0.5 font-mono text-[11px] text-muted-foreground">
                <FileText className="size-3.5" />
                Notes
              </span>
            ) : (
              <span className="inline-flex items-center gap-1 rounded-full border border-border/60 bg-muted/40 px-2 py-0.5 font-mono text-[11px] text-muted-foreground">
                <ArrowSquareOut className="size-3.5" />
                Link
              </span>
            )}

            {/* Reading progress pill */}
            {resource.myPercentRead != null && resource.myPercentRead > 0 && (
              <Badge
                variant="outline"
                className="border-emerald-500/30 bg-emerald-500/10 text-emerald-600 dark:text-emerald-400 font-mono text-[11px]"
              >
                {resource.myPercentRead}% read
              </Badge>
            )}
          </div>

          <BookmarkButton
            resourceId={resource.id}
            initialBookmarked={resource.isBookmarked}
            onChange={(bookmarked) =>
              onBookmarkChange?.(resource.id, bookmarked)
            }
          />
        </div>

        {/* Title */}
        <div className="space-y-1">
          <h3 className="font-serif text-lg font-medium leading-snug tracking-tight text-foreground">
            <Link
              to={`/resources/${resource.id}`}
              className="hover:text-primary transition-colors group-hover:underline underline-offset-4 decoration-border hover:decoration-primary"
            >
              {resource.title}
            </Link>
          </h3>
        </div>
      </CardHeader>

      <CardContent className="space-y-3 pt-0">
        <div className="flex flex-wrap items-center justify-between gap-3 pt-2 border-t border-border/50 text-xs text-muted-foreground">
          {/* Author & Timestamp */}
          <div className="flex items-center gap-1.5 truncate">
            <span>by</span>
            <span className="font-medium text-foreground/80">
              @{resource.authorNickname || "anonymous"}
            </span>
            <span>•</span>
            <span title={resource.createdAt}>
              {formatRelativeTime(resource.createdAt)}
            </span>
          </div>

          {/* Actions: VoteWidget and optional external link */}
          <div className="flex items-center gap-2 shrink-0">
            {!isMarkdown && hasExternalUrl && (
              <a
                href={resource.url!}
                target="_blank"
                rel="noopener noreferrer"
                className="inline-flex items-center gap-1 rounded-md px-2 py-1 text-xs font-mono text-muted-foreground hover:bg-muted hover:text-foreground transition-colors border border-border/50"
                title="Open original resource"
              >
                <ArrowSquareOut className="size-3.5" />
                <span>Visit</span>
              </a>
            )}

            <VoteWidget
              resourceId={resource.id}
              initialCount={resource.upvoteCount}
              initialVote={resource.myVote}
              onChange={(count, myVote) =>
                onVoteChange?.(resource.id, count, myVote)
              }
            />
          </div>
        </div>
      </CardContent>
    </Card>
  );
}
