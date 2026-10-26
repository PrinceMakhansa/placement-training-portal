import { Link } from "react-router-dom";
import { ArrowSquareOut, FileText } from "@phosphor-icons/react";
import { cn } from "@/shared/lib/utils";
import { VoteWidget } from "./VoteWidget";
import { BookmarkButton } from "./BookmarkButton";
import {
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
  const topicLabel = getTopicDisplayName(resource.topic, "badge");
  const isMarkdown = resource.format === "markdown";
  const hasExternalUrl = Boolean(resource.url);

  return (
    <article
      className={cn(
        "group flex flex-col justify-between border-t border-border py-6",
        className,
      )}
    >
      <div className="flex items-start justify-between gap-4">
        <div className="flex flex-wrap items-center gap-3 font-mono text-[11.5px] text-muted-foreground">
          <span>{topicLabel}</span>
          <span className="text-border">/</span>
          <span className="inline-flex items-center gap-1">
            {isMarkdown ? (
              <FileText className="size-3.5" />
            ) : (
              <ArrowSquareOut className="size-3.5" />
            )}
            {isMarkdown ? "Notes" : "Link"}
          </span>
          {resource.myPercentRead != null && resource.myPercentRead > 0 && (
            <>
              <span className="text-border">/</span>
              <span className="text-primary">{resource.myPercentRead}% read</span>
            </>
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

      <h3 className="mt-3 max-w-[34ch] font-serif text-[24px] leading-[1.15] tracking-[-0.015em] text-foreground transition-colors group-hover:text-primary">
        <Link to={`/resources/${resource.id}`}>{resource.title}</Link>
      </h3>

      <div className="mt-3 flex flex-wrap items-center justify-between gap-3 border-t border-inner-line pt-3 text-[12.5px] text-muted-foreground">
        <div className="flex items-center gap-1.5 truncate font-mono">
          <span>@{resource.authorNickname || "anonymous"}</span>
          <span className="text-border">/</span>
          <span title={resource.createdAt}>
            {formatRelativeTime(resource.createdAt)}
          </span>
        </div>

        <div className="flex shrink-0 items-center gap-2">
          {!isMarkdown && hasExternalUrl && (
            <a
              href={resource.url!}
              target="_blank"
              rel="noopener noreferrer"
              className="inline-flex items-center gap-1 rounded-md border border-border px-2 py-1 font-mono text-[11.5px] text-muted-foreground transition-colors hover:border-primary/30 hover:text-primary"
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
    </article>
  );
}
