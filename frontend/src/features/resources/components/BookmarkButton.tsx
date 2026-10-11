import { useState } from "react";
import { BookmarkSimple } from "@phosphor-icons/react";
import { bookmarkResource, removeBookmarkResource } from "../api";
import { cn } from "@/shared/lib/utils";

export type BookmarkButtonProps = {
  resourceId: number;
  initialBookmarked: boolean;
  onChange?: (bookmarked: boolean) => void;
  className?: string;
};

export function BookmarkButton({
  resourceId,
  initialBookmarked,
  onChange,
  className,
}: BookmarkButtonProps) {
  const [prevInitial, setPrevInitial] = useState(initialBookmarked);
  const [override, setOverride] = useState<boolean | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  if (prevInitial !== initialBookmarked) {
    setPrevInitial(initialBookmarked);
    setOverride(null);
  }

  const isBookmarked = override !== null ? override : initialBookmarked;

  const handleToggle = async (e: React.MouseEvent) => {
    e.preventDefault();
    e.stopPropagation();

    if (isSubmitting) return;

    const prev = isBookmarked;
    const next = !prev;

    // Optimistic update
    setOverride(next);
    onChange?.(next);
    setIsSubmitting(true);

    try {
      if (next) {
        await bookmarkResource(resourceId);
      } else {
        await removeBookmarkResource(resourceId);
      }
    } catch {
      // Revert on error
      setOverride(prev);
      onChange?.(prev);
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <button
      type="button"
      disabled={isSubmitting}
      onClick={handleToggle}
      className={cn(
        "inline-flex items-center justify-center rounded-md p-1.5 transition-colors cursor-pointer disabled:cursor-not-allowed",
        isBookmarked
          ? "bg-amber-500/10 text-amber-500 hover:bg-amber-500/20 dark:text-amber-400"
          : "text-muted-foreground hover:bg-muted hover:text-foreground",
        className
      )}
      title={isBookmarked ? "Remove bookmark" : "Bookmark resource"}
      aria-label={isBookmarked ? "Remove bookmark" : "Bookmark resource"}
      aria-pressed={isBookmarked}
    >
      <BookmarkSimple
        weight={isBookmarked ? "fill" : "regular"}
        className="size-4"
      />
    </button>
  );
}
