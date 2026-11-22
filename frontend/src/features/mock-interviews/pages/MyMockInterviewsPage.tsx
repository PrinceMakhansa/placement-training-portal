import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { CaretLeft, CaretRight, MicrophoneStage } from "@phosphor-icons/react";
import { AppShell } from "@/shared/layout/AppShell";
import { PageHeader } from "@/shared/layout/PageHeader";
import { Button } from "@/shared/ui/button";
import { toApiError } from "@/shared/api/errors";
import { useSessionStore } from "@/features/session/stores/useSessionStore";
import { AuthRequiredGate } from "@/features/session/components/AuthRequiredGate";
import { fetchMyMockInterviews } from "../api";
import type { MockInterviewHistory } from "../types";

function formatDate(value: string) {
  return new Date(value).toLocaleString(undefined, {
    month: "short",
    day: "numeric",
    hour: "2-digit",
    minute: "2-digit",
  });
}

export function MyMockInterviewsPage() {
  const token = useSessionStore((state) => state.token);
  const [items, setItems] = useState<MockInterviewHistory[]>([]);
  const [total, setTotal] = useState(0);
  const [page, setPage] = useState(1);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const pageSize = 15;

  useEffect(() => {
    if (!token) return;
    let cancelled = false;
    setIsLoading(true);

    fetchMyMockInterviews(page, pageSize)
      .then((response) => {
        if (cancelled) return;
        setItems(response.data);
        setTotal(response.meta.total);
        setError(null);
      })
      .catch((err: unknown) => {
        if (!cancelled) setError(toApiError(err).message);
      })
      .finally(() => {
        if (!cancelled) setIsLoading(false);
      });

    return () => {
      cancelled = true;
    };
  }, [token, page]);

  if (!token) {
    return (
      <AuthRequiredGate
        title="Pick a nickname to see your sessions"
        description="Choose a guest nickname or sign in to revisit your mock interview history."
      />
    );
  }

  const totalPages = Math.max(1, Math.ceil(total / pageSize));

  return (
    <AppShell className="max-w-[1000px] py-14 space-y-10">
      <PageHeader
        kicker="Interviews"
        title="My mock interviews"
        description="Your practice rounds, with self-ratings and the prompts you worked through."
        actions={
          <Button asChild size="sm">
            <Link to="/mock-interviews">New round</Link>
          </Button>
        }
      />

      {error ? <p className="text-sm text-danger">{error}</p> : null}
      {isLoading ? (
        <p className="font-mono text-[11px] uppercase tracking-[0.08em] text-muted-foreground">
          Loading…
        </p>
      ) : items.length === 0 ? (
        <div className="rounded-xl border border-border bg-card px-6 py-14 text-center">
          <MicrophoneStage className="mx-auto size-7 text-muted-foreground" aria-hidden />
          <p className="mt-4 font-serif text-xl text-foreground">No sessions yet</p>
          <p className="mt-2 text-sm text-muted-foreground">
            Set up a short round and talk through a few prompts.
          </p>
        </div>
      ) : (
        <div className="divide-y divide-border border-y border-border">
          {items.map((item) => (
            <article
              key={item.id}
              className="flex flex-col gap-3 py-5 sm:flex-row sm:items-center sm:justify-between"
            >
              <div>
                <h2 className="font-medium text-foreground">
                  <Link to={`/mock-interviews/${item.id}`} className="hover:text-primary">
                    {item.topics.join(" · ")}
                  </Link>
                </h2>
                <p className="mt-1 font-mono text-[11px] uppercase tracking-[0.06em] text-muted-foreground">
                  {item.questionCount} prompts · {formatDate(item.startedAt)}
                </p>
              </div>
              <div className="flex items-center gap-4">
                <span className="font-mono text-xs text-primary">
                  {item.totalSelfScore !== null
                    ? `${item.totalSelfScore.toFixed(2)} / 5`
                    : item.completedAt
                      ? "unrated"
                      : "in progress"}
                </span>
                <Link
                  to={`/mock-interviews/${item.id}`}
                  className="font-mono text-[10px] uppercase tracking-[0.08em] text-muted-foreground hover:text-primary"
                >
                  Open
                </Link>
              </div>
            </article>
          ))}
        </div>
      )}

      {totalPages > 1 ? (
        <div className="flex items-center justify-between font-mono text-[11px] text-muted-foreground">
          <span>Page {page} of {totalPages}</span>
          <div className="flex gap-2">
            <Button
              variant="outline"
              size="sm"
              disabled={page <= 1}
              onClick={() => setPage((value) => value - 1)}
            >
              <CaretLeft /> Previous
            </Button>
            <Button
              variant="outline"
              size="sm"
              disabled={page >= totalPages}
              onClick={() => setPage((value) => value + 1)}
            >
              Next <CaretRight />
            </Button>
          </div>
        </div>
      ) : null}
    </AppShell>
  );
}
