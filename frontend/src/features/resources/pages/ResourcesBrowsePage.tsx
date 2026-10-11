import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import {
  Plus,
  BookmarkSimple,
  CaretLeft,
  CaretRight,
  SpinnerGap,
  Books,
} from "@phosphor-icons/react";
import { AppShell } from "@/shared/layout/AppShell";
import { Button } from "@/shared/ui/button";
import { useSessionStore } from "@/features/session/stores/useSessionStore";
import { fetchResources } from "../api";
import { ResourceCard, ResourceFilters } from "../components";
import type {
  ResourceFormat,
  ResourceSummary,
  ResourceTopic,
} from "../types";

export function ResourcesBrowsePage() {
  const [resources, setResources] = useState<ResourceSummary[]>([]);
  const [total, setTotal] = useState(0);
  const [page, setPage] = useState(1);
  const pageSize = 12;

  const [topic, setTopic] = useState<string | undefined>();
  const [format, setFormat] = useState<string | undefined>();
  const [sort, setSort] = useState<"upvotes" | "newest">("upvotes");
  const [search, setSearch] = useState("");
  const [debouncedSearch, setDebouncedSearch] = useState("");

  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const token = useSessionStore((state) => state.token);
  const openModal = useSessionStore((state) => state.openModal);

  useEffect(() => {
    const handler = setTimeout(() => {
      setDebouncedSearch(search);
      setPage(1);
    }, 300);
    return () => clearTimeout(handler);
  }, [search]);

  useEffect(() => {
    let isCancelled = false;

    async function loadResources() {
      setIsLoading(true);
      setError(null);

      try {
        const response = await fetchResources({
          topic: topic as ResourceTopic | undefined,
          format: format as ResourceFormat | undefined,
          q: debouncedSearch.trim() || undefined,
          sort,
          page,
          pageSize,
        });

        if (!isCancelled) {
          setResources(response.data);
          setTotal(response.meta.total);
        }
      } catch (err: unknown) {
        if (!isCancelled) {
          setError(
            err instanceof Error
              ? err.message
              : "Unable to load resources from server."
          );
        }
      } finally {
        if (!isCancelled) {
          setIsLoading(false);
        }
      }
    }

    void loadResources();

    return () => {
      isCancelled = true;
    };
  }, [topic, format, debouncedSearch, sort, page, token]);

  const totalPages = Math.max(1, Math.ceil(total / pageSize));

  function handleResetFilters() {
    setTopic(undefined);
    setFormat(undefined);
    setSearch("");
    setDebouncedSearch("");
    setSort("upvotes");
    setPage(1);
  }

  function handleVoteChange(
    resourceId: number,
    count: number,
    myVote: number | null
  ) {
    setResources((prev) =>
      prev.map((r) =>
        r.id === resourceId
          ? { ...r, upvoteCount: count, myVote }
          : r
      )
    );
  }

  function handleBookmarkChange(resourceId: number, isBookmarked: boolean) {
    setResources((prev) =>
      prev.map((r) =>
        r.id === resourceId
          ? { ...r, isBookmarked }
          : r
      )
    );
  }

  return (
    <AppShell className="max-w-[1120px] py-10 space-y-8">
      {/* Page Header */}
      <div className="flex flex-col gap-4 sm:flex-row sm:items-start sm:justify-between">
        <div className="space-y-2">
          <div className="flex items-center gap-2 font-mono text-xs uppercase tracking-[0.14em] text-muted-foreground">
            <Books weight="bold" className="size-4 text-primary" />
            <span>Resource Library</span>
          </div>
          <h1 className="font-serif text-3xl md:text-4xl font-normal tracking-tight text-foreground">
            Study Materials & Guides
          </h1>
          <p className="text-sm md:text-base text-muted-foreground max-w-2xl">
            Community-curated study notes, cheat sheets, and external links to
            accelerate your placement preparation.
          </p>
        </div>

        <div className="flex items-center gap-2.5 shrink-0">
          <Button variant="outline" size="sm" asChild>
            <Link to="/me/bookmarks" className="gap-1.5">
              <BookmarkSimple weight="bold" className="size-4" />
              <span>Bookmarks</span>
            </Link>
          </Button>
          <Button size="sm" asChild>
            <Link to="/resources/new" className="gap-1.5">
              <Plus weight="bold" className="size-4" />
              <span>Add Resource</span>
            </Link>
          </Button>
        </div>
      </div>

      {/* Filters Toolbar */}
      <ResourceFilters
        topic={topic}
        format={format}
        q={search}
        sort={sort}
        onTopicChange={(t) => {
          setTopic(t);
          setPage(1);
        }}
        onFormatChange={(f) => {
          setFormat(f);
          setPage(1);
        }}
        onSearchChange={setSearch}
        onSortChange={(s) => {
          setSort(s);
          setPage(1);
        }}
        onReset={handleResetFilters}
      />

      {/* Results Count & Meta */}
      <div className="flex items-center justify-between text-xs font-mono text-muted-foreground pt-1">
        <span>
          Showing {resources.length} of {total} resources
        </span>
        {totalPages > 1 && (
          <span>
            Page {page} of {totalPages}
          </span>
        )}
      </div>

      {/* Body States */}
      {isLoading ? (
        <div className="flex flex-col items-center justify-center py-24 text-muted-foreground space-y-3">
          <SpinnerGap weight="bold" className="size-8 animate-spin text-primary" />
          <p className="text-sm">Loading resources...</p>
        </div>
      ) : error ? (
        <div className="rounded-xl border border-destructive/20 bg-destructive/10 p-6 text-center text-sm text-destructive">
          <p className="font-medium">Failed to load resources</p>
          <p className="mt-1 text-xs">{error}</p>
          {error.toLowerCase().includes("session token") || !token ? (
            <div className="mt-4 flex flex-col items-center gap-2">
              <p className="text-xs text-muted-foreground">
                Set a nickname to start browsing resources and saving bookmarks.
              </p>
              <Button size="sm" onClick={openModal}>
                Set Nickname
              </Button>
            </div>
          ) : (
            <Button
              variant="outline"
              size="sm"
              onClick={() => setPage(1)}
              className="mt-4"
            >
              Try Again
            </Button>
          )}
        </div>
      ) : resources.length === 0 ? (
        <div className="rounded-xl border border-dashed border-border py-20 text-center space-y-4">
          <div className="mx-auto flex size-12 items-center justify-center rounded-full bg-muted">
            <Books weight="bold" className="size-6 text-muted-foreground" />
          </div>
          <div className="space-y-1">
            <p className="font-serif text-xl text-foreground">No resources found</p>
            <p className="text-sm text-muted-foreground max-w-sm mx-auto">
              Try adjusting your search criteria, clearing topic or format filters,
              or be the first to share one!
            </p>
          </div>
          <div className="flex items-center justify-center gap-3 pt-1">
            <Button variant="outline" size="sm" onClick={handleResetFilters}>
              Clear all filters
            </Button>
            <Button size="sm" asChild>
              <Link to="/resources/new">
                <Plus weight="bold" className="mr-1.5 size-3.5" />
                Add Resource
              </Link>
            </Button>
          </div>
        </div>
      ) : (
        <div className="grid grid-cols-1 gap-4 md:grid-cols-2 lg:grid-cols-3">
          {resources.map((resource) => (
            <ResourceCard
              key={resource.id}
              resource={resource}
              onVoteChange={handleVoteChange}
              onBookmarkChange={handleBookmarkChange}
            />
          ))}
        </div>
      )}

      {/* Pagination Controls */}
      {totalPages > 1 && (
        <div className="flex items-center justify-center gap-2 pt-6">
          <Button
            variant="outline"
            size="sm"
            disabled={page <= 1}
            onClick={() => setPage((p) => Math.max(1, p - 1))}
          >
            <CaretLeft weight="bold" className="mr-1 size-3.5" />
            Previous
          </Button>

          <div className="hidden sm:flex items-center gap-1">
            {Array.from({ length: totalPages }, (_, i) => i + 1)
              .filter(
                (p) => p === 1 || p === totalPages || Math.abs(p - page) <= 1
              )
              .map((p, idx, arr) => {
                const prev = arr[idx - 1];
                const showEllipsis = prev && p - prev > 1;
                return (
                  <div key={p} className="flex items-center gap-1">
                    {showEllipsis && (
                      <span className="px-1 text-xs text-muted-foreground">
                        …
                      </span>
                    )}
                    <Button
                      variant={p === page ? "default" : "outline"}
                      size="sm"
                      onClick={() => setPage(p)}
                      className="size-8 p-0 text-xs font-mono"
                    >
                      {p}
                    </Button>
                  </div>
                );
              })}
          </div>

          <span className="sm:hidden font-mono text-xs text-muted-foreground px-2">
            {page} / {totalPages}
          </span>

          <Button
            variant="outline"
            size="sm"
            disabled={page >= totalPages}
            onClick={() => setPage((p) => Math.min(totalPages, p + 1))}
          >
            Next
            <CaretRight weight="bold" className="ml-1 size-3.5" />
          </Button>
        </div>
      )}
    </AppShell>
  );
}
