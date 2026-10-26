import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import {
  BookmarkSimple,
  Books,
  ArrowLeft,
  CaretLeft,
  CaretRight,
  SpinnerGap,
} from "@phosphor-icons/react";
import { AppShell } from "@/shared/layout/AppShell";
import { PageHeader } from "@/shared/layout/PageHeader";
import { Button } from "@/shared/ui/button";
import { useSessionStore } from "@/features/session/stores/useSessionStore";
import { fetchMyBookmarks } from "../api";
import { ResourceCard } from "../components";
import type { ResourceSummary } from "../types";

export function BookmarksPage() {
  const [bookmarks, setBookmarks] = useState<ResourceSummary[]>([]);
  const [total, setTotal] = useState(0);
  const [page, setPage] = useState(1);
  const [reloadKey, setReloadKey] = useState(0);
  const pageSize = 12;

  const token = useSessionStore((state) => state.token);
  const user = useSessionStore((state) => state.user);
  const status = useSessionStore((state) => state.status);
  const openAuthDialog = useSessionStore((state) => state.openAuthDialog);
  const openModal = useSessionStore((state) => state.openModal);

  const [isLoading, setIsLoading] = useState(Boolean(token));
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!token) {
      return;
    }

    let isCancelled = false;

    async function loadBookmarks() {
      setIsLoading(true);
      setError(null);

      try {
        const response = await fetchMyBookmarks({
          page,
          pageSize,
        });

        if (!isCancelled) {
          setBookmarks(response.data);
          setTotal(response.meta.total);
        }
      } catch (err: unknown) {
        if (!isCancelled) {
          setError(
            err instanceof Error
              ? err.message
              : "Unable to load bookmarks from server."
          );
        }
      } finally {
        if (!isCancelled) {
          setIsLoading(false);
        }
      }
    }

    void loadBookmarks();

    return () => {
      isCancelled = true;
    };
  }, [page, token, reloadKey]);

  const totalPages = Math.max(1, Math.ceil(total / pageSize));

  function handleVoteChange(
    resourceId: number,
    count: number,
    myVote: number | null
  ) {
    setBookmarks((prev) =>
      prev.map((r) =>
        r.id === resourceId ? { ...r, upvoteCount: count, myVote } : r
      )
    );
  }

  function handleBookmarkChange(resourceId: number, isBookmarked: boolean) {
    if (!isBookmarked) {
      setBookmarks((prev) => prev.filter((r) => r.id !== resourceId));
      setTotal((prev) => Math.max(0, prev - 1));
    } else {
      setBookmarks((prev) =>
        prev.map((r) =>
          r.id === resourceId ? { ...r, isBookmarked } : r
        )
      );
    }
  }

  if (status === "guest" || user?.isGuest) {
    return (
      <AppShell className="max-w-[1200px] py-14 space-y-10">
        <PageHeader
          kicker="Saved bookmarks"
          title="Saved bookmarks"
          description="Quick access to your saved study notes and guides for quick reference."
        />
        <div className="rounded-xl border border-primary/20 bg-primary/5 p-8 text-center max-w-lg mx-auto space-y-3">
          <p className="font-serif text-2xl text-foreground">Permanent Account Required</p>
          <p className="text-sm text-muted-foreground">
            You are currently in a temporary guest session. Create or sign in to a permanent account to save study bookmarks across visits.
          </p>
          <div className="pt-2 flex justify-center gap-3">
            <Button onClick={() => openAuthDialog("register")}>Create Account</Button>
            <Button variant="outline" onClick={() => openAuthDialog("login")}>Sign In</Button>
          </div>
        </div>
      </AppShell>
    );
  }

  return (
    <AppShell className="max-w-[1200px] py-14 space-y-10">
      <PageHeader
        kicker="Saved bookmarks"
        title="Saved bookmarks"
        description="Quick access to your saved study notes and guides for quick reference."
        actions={
          <Button variant="outline" size="sm" asChild>
            <Link to="/resources" className="gap-1.5">
              <ArrowLeft weight="bold" className="size-4" />
              <span>Explore resources</span>
            </Link>
          </Button>
        }
      />

      {/* Results Count & Meta */}
      {token && !isLoading && !error && bookmarks.length > 0 && (
        <div className="flex items-center justify-between font-mono text-[12.5px] text-muted-foreground">
          <span>
            Showing {bookmarks.length} of {total}{" "}
            {total === 1 ? "bookmark" : "bookmarks"}
          </span>
          {totalPages > 1 && (
            <span>
              Page {page} of {totalPages}
            </span>
          )}
        </div>
      )}

      {/* Body States */}
      {!token ? (
        <div className="border-y border-border py-20 text-center space-y-4">
          <div className="mx-auto flex size-12 items-center justify-center rounded-full bg-muted">
            <BookmarkSimple weight="bold" className="size-6 text-muted-foreground" />
          </div>
          <div className="space-y-1">
            <p className="font-serif text-[26px] text-foreground">Nickname required</p>
            <p className="text-sm text-muted-foreground max-w-sm mx-auto">
              Set a nickname to view and manage your saved bookmarks across sessions.
            </p>
          </div>
          <div className="pt-1">
            <Button size="sm" onClick={openModal}>
              Set Nickname
            </Button>
          </div>
        </div>
      ) : isLoading ? (
        <div className="flex flex-col items-center justify-center py-24 text-muted-foreground space-y-3">
          <SpinnerGap weight="bold" className="size-8 animate-spin text-primary" />
          <p className="text-sm">Loading bookmarks...</p>
        </div>
      ) : error ? (
        <div className="border-y border-danger/25 bg-danger-bg/40 px-6 py-8 text-center text-sm text-danger">
          <p className="font-medium">Failed to load bookmarks</p>
          <p className="mt-1 text-xs">{error}</p>
          {error.toLowerCase().includes("session token") ||
          error.toLowerCase().includes("unauthorized") ? (
            <div className="mt-4 flex flex-col items-center gap-2">
              <p className="text-xs text-muted-foreground">
                Set a nickname to access your bookmarks.
              </p>
              <Button size="sm" onClick={openModal}>
                Set Nickname
              </Button>
            </div>
          ) : (
            <Button
              variant="outline"
              size="sm"
              onClick={() => setReloadKey((k) => k + 1)}
              className="mt-4"
            >
              Try Again
            </Button>
          )}
        </div>
      ) : bookmarks.length === 0 ? (
        <div className="border-y border-border py-20 text-center space-y-4">
          <div className="mx-auto flex size-12 items-center justify-center rounded-full bg-muted">
            <Books weight="bold" className="size-6 text-muted-foreground" />
          </div>
          <div className="space-y-1">
            <p className="font-serif text-[26px] text-foreground">No bookmarks yet</p>
            <p className="text-sm text-muted-foreground max-w-sm mx-auto">
              Browse resources to save study notes and guides for quick reference.
            </p>
          </div>
          <div className="pt-1">
            <Button size="sm" asChild>
              <Link to="/resources">
                Browse Resources
              </Link>
            </Button>
          </div>
        </div>
      ) : (
        <div className="grid grid-cols-1 gap-x-12 md:grid-cols-2">
          {bookmarks.map((resource) => (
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
      {totalPages > 1 && bookmarks.length > 0 && (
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
