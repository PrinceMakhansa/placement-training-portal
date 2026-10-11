import { MagnifyingGlass, X, CaretDown } from "@phosphor-icons/react";
import { Input } from "@/shared/ui/input";
import { Button } from "@/shared/ui/button";
import { RESOURCE_TOPIC_OPTIONS } from "../constants";
import { cn } from "@/shared/lib/utils";

export type ResourceFiltersProps = {
  topic?: string;
  format?: string;
  q?: string;
  sort?: "upvotes" | "newest";
  onTopicChange: (topic?: string) => void;
  onFormatChange: (format?: string) => void;
  onSearchChange: (q: string) => void;
  onSortChange: (sort: "upvotes" | "newest") => void;
  onReset: () => void;
};

const FORMAT_OPTIONS = [
  { value: undefined, label: "All Formats" },
  { value: "markdown", label: "Study Notes" },
  { value: "link", label: "External Links" },
] as const;

export function ResourceFilters({
  topic,
  format,
  q = "",
  sort = "upvotes",
  onTopicChange,
  onFormatChange,
  onSearchChange,
  onSortChange,
  onReset,
}: ResourceFiltersProps) {
  const hasActiveFilters = Boolean(
    topic || format || q || (sort && sort !== "upvotes")
  );

  return (
    <div className="space-y-4 rounded-xl border border-border bg-card/60 p-4 shadow-sm">
      {/* Search Bar & Sort Dropdown */}
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <div className="relative flex-1">
          <MagnifyingGlass
            weight="bold"
            className="absolute left-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground"
          />
          <Input
            type="text"
            placeholder="Search resources by title or keyword..."
            value={q}
            onChange={(e) => onSearchChange(e.target.value)}
            className="pl-9 pr-8 bg-background"
          />
          {q && (
            <button
              type="button"
              onClick={() => onSearchChange("")}
              className="absolute right-2.5 top-1/2 -translate-y-1/2 text-muted-foreground hover:text-foreground cursor-pointer"
              title="Clear search"
              aria-label="Clear search"
            >
              <X weight="bold" className="size-3.5" />
            </button>
          )}
        </div>

        {/* Sort Select */}
        <div className="flex items-center gap-2">
          <span className="font-mono text-xs uppercase tracking-wider text-muted-foreground shrink-0">
            Sort by:
          </span>
          <div className="relative">
            <select
              value={sort}
              onChange={(e) =>
                onSortChange(e.target.value as "upvotes" | "newest")
              }
              aria-label="Sort resources"
              className="appearance-none rounded-md border border-border bg-background py-1.5 pl-3 pr-8 text-xs font-medium text-foreground shadow-xs focus:border-primary focus:outline-none focus:ring-1 focus:ring-primary cursor-pointer"
            >
              <option value="upvotes">Most Upvoted</option>
              <option value="newest">Newest</option>
            </select>
            <CaretDown
              weight="bold"
              className="pointer-events-none absolute right-2.5 top-1/2 size-3 -translate-y-1/2 text-muted-foreground"
            />
          </div>
        </div>
      </div>

      {/* Topic Chips */}
      <div className="flex flex-wrap items-center gap-1.5">
        <span className="font-mono text-xs uppercase tracking-wider text-muted-foreground mr-1 shrink-0">
          Topic:
        </span>
        <Button
          type="button"
          size="sm"
          variant={!topic ? "default" : "outline"}
          onClick={() => onTopicChange(undefined)}
          className={cn("h-7 text-xs rounded-full cursor-pointer", !topic && "shadow-xs")}
        >
          All
        </Button>
        {RESOURCE_TOPIC_OPTIONS.map((t) => {
          const isSelected = topic === t.value;
          return (
            <Button
              key={t.value}
              type="button"
              size="sm"
              variant={isSelected ? "default" : "outline"}
              onClick={() => onTopicChange(isSelected ? undefined : t.value)}
              className={cn(
                "h-7 text-xs rounded-full cursor-pointer",
                isSelected && "shadow-xs"
              )}
            >
              {t.label}
            </Button>
          );
        })}
      </div>

      {/* Format Toggle & Reset Action */}
      <div className="flex flex-wrap items-center justify-between gap-3 pt-1 border-t border-border/50">
        <div className="flex flex-wrap items-center gap-1.5">
          <span className="font-mono text-xs uppercase tracking-wider text-muted-foreground mr-1 shrink-0">
            Format:
          </span>
          {FORMAT_OPTIONS.map((opt) => {
            const isSelected =
              opt.value === undefined ? !format : format === opt.value;
            return (
              <Button
                key={opt.label}
                type="button"
                size="sm"
                variant={isSelected ? "default" : "outline"}
                onClick={() =>
                  onFormatChange(
                    opt.value === undefined
                      ? undefined
                      : isSelected
                      ? undefined
                      : opt.value
                  )
                }
                className={cn("h-7 text-xs rounded-full cursor-pointer")}
              >
                {opt.label}
              </Button>
            );
          })}
        </div>

        {hasActiveFilters && (
          <Button
            type="button"
            variant="ghost"
            size="sm"
            onClick={onReset}
            className="h-7 text-xs text-muted-foreground hover:text-foreground cursor-pointer gap-1"
          >
            <X weight="bold" className="size-3" />
            Reset Filters
          </Button>
        )}
      </div>
    </div>
  );
}
