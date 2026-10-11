import { useState } from "react";
import { ThumbsUp, ThumbsDown } from "@phosphor-icons/react";
import { voteResource, removeVoteResource } from "../api";
import { cn } from "@/shared/lib/utils";

export type VoteWidgetProps = {
  resourceId: number;
  initialCount: number;
  initialVote?: number | null;
  onChange?: (count: number, myVote: number | null) => void;
  className?: string;
};

export function VoteWidget({
  resourceId,
  initialCount,
  initialVote = null,
  onChange,
  className,
}: VoteWidgetProps) {
  const currentInitialVote = initialVote ?? null;
  const [prevProps, setPrevProps] = useState({
    initialCount,
    initialVote: currentInitialVote,
  });
  const [override, setOverride] = useState<{
    count: number;
    myVote: number | null;
  } | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  if (
    prevProps.initialCount !== initialCount ||
    prevProps.initialVote !== currentInitialVote
  ) {
    setPrevProps({ initialCount, initialVote: currentInitialVote });
    setOverride(null);
  }

  const count = override !== null ? override.count : initialCount;
  const myVote = override !== null ? override.myVote : currentInitialVote;

  const handleVote = async (value: 1 | -1) => {
    if (isSubmitting) return;

    const prevCount = count;
    const prevVote = myVote;

    let nextVote: number | null = null;
    let delta = 0;

    if (myVote === value) {
      // Toggle off current vote
      nextVote = null;
      delta = value === 1 ? -1 : 1;
    } else if (myVote === null || myVote === 0) {
      nextVote = value;
      delta = value === 1 ? 1 : -1;
    } else {
      // Changing from -1 to 1 or 1 to -1
      nextVote = value;
      delta = value === 1 ? 2 : -2;
    }

    const optimisticCount = prevCount + delta;

    // Apply optimistic update
    setOverride({ count: optimisticCount, myVote: nextVote });
    onChange?.(optimisticCount, nextVote);
    setIsSubmitting(true);

    try {
      if (nextVote === null) {
        const res = await removeVoteResource(resourceId);
        setOverride({ count: res.upvoteCount, myVote: res.myVote });
        onChange?.(res.upvoteCount, res.myVote);
      } else {
        const res = await voteResource(resourceId, nextVote as 1 | -1);
        setOverride({ count: res.upvoteCount, myVote: res.myVote });
        onChange?.(res.upvoteCount, res.myVote);
      }
    } catch {
      // Rollback on failure
      setOverride({ count: prevCount, myVote: prevVote });
      onChange?.(prevCount, prevVote);
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <div
      className={cn(
        "inline-flex items-center rounded-md border border-border/70 bg-card p-0.5 text-xs shadow-xs",
        className
      )}
    >
      <button
        type="button"
        disabled={isSubmitting}
        onClick={() => handleVote(1)}
        className={cn(
          "inline-flex items-center justify-center gap-1 rounded px-1.5 py-1 text-xs font-medium transition-colors cursor-pointer disabled:cursor-not-allowed",
          myVote === 1
            ? "bg-emerald-500/15 text-emerald-600 dark:bg-emerald-500/20 dark:text-emerald-400"
            : "text-muted-foreground hover:bg-muted hover:text-foreground"
        )}
        title="Upvote"
        aria-label="Upvote"
        aria-pressed={myVote === 1}
      >
        <ThumbsUp
          weight={myVote === 1 ? "fill" : "regular"}
          className="size-3.5"
        />
      </button>

      <span
        className={cn(
          "min-w-6 px-1 text-center font-mono text-xs font-semibold tabular-nums",
          myVote === 1 && "text-emerald-600 dark:text-emerald-400",
          myVote === -1 && "text-rose-600 dark:text-rose-400",
          myVote === null && "text-foreground/80"
        )}
      >
        {count}
      </span>

      <button
        type="button"
        disabled={isSubmitting}
        onClick={() => handleVote(-1)}
        className={cn(
          "inline-flex items-center justify-center gap-1 rounded px-1.5 py-1 text-xs font-medium transition-colors cursor-pointer disabled:cursor-not-allowed",
          myVote === -1
            ? "bg-rose-500/15 text-rose-600 dark:bg-rose-500/20 dark:text-rose-400"
            : "text-muted-foreground hover:bg-muted hover:text-foreground"
        )}
        title="Downvote"
        aria-label="Downvote"
        aria-pressed={myVote === -1}
      >
        <ThumbsDown
          weight={myVote === -1 ? "fill" : "regular"}
          className="size-3.5"
        />
      </button>
    </div>
  );
}
