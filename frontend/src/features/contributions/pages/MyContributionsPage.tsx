import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { CaretLeft, CaretRight, NotePencil } from "@phosphor-icons/react";
import { AppShell } from "@/shared/layout/AppShell";
import { PageHeader } from "@/shared/layout/PageHeader";
import { Button } from "@/shared/ui/button";
import { toApiError } from "@/shared/api/errors";
import { useSessionStore } from "@/features/session/stores/useSessionStore";
import { AuthRequiredGate } from "@/features/session/components/AuthRequiredGate";
import { fetchMyContributions } from "../api";
import type { MyContribution, ContributionStatus } from "../types";

const STATUS_CLASS: Record<ContributionStatus, string> = {
  pending: "border-border bg-secondary text-muted-foreground",
  approved: "border-primary bg-primary/5 text-primary",
  rejected: "border-danger bg-danger-bg text-danger",
};

const STATUS_LABEL: Record<ContributionStatus, string> = {
  pending: "Pending",
  approved: "Approved",
  rejected: "Rejected",
};

function formatDate(value: string) {
  return new Date(value).toLocaleDateString(undefined, {
    month: "short",
    day: "numeric",
    year: "numeric",
  });
}

export function MyContributionsPage() {
  const token = useSessionStore((state) => state.token);
  const [items, setItems] = useState<MyContribution[]>([]);
  const [total, setTotal] = useState(0);
  const [page, setPage] = useState(1);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const pageSize = 15;

  useEffect(() => {
    if (!token) return;
    let cancelled = false;
    setIsLoading(true);

    fetchMyContributions(page, pageSize)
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
        title="Pick a nickname to see your submissions"
        description="Choose a guest nickname or sign in to track the questions you have contributed."
      />
    );
  }

  const totalPages = Math.max(1, Math.ceil(total / pageSize));

  return (
    <AppShell className="max-w-[1000px] py-14 space-y-10">
      <PageHeader
        kicker="Community"
        title="My contributions"
        description="Every question you have suggested, and where it stands in review."
        actions={
          <Button asChild size="sm">
            <Link to="/contribute">New contribution</Link>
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
          <NotePencil className="mx-auto size-7 text-muted-foreground" aria-hidden />
          <p className="mt-4 font-serif text-xl text-foreground">Nothing submitted yet</p>
          <p className="mt-2 text-sm text-muted-foreground">
            Suggest a question and it will show up here while it waits for review.
          </p>
        </div>
      ) : (
        <div className="divide-y divide-border border-y border-border">
          {items.map((item) => (
            <article key={item.id} className="flex flex-col gap-3 py-5 sm:flex-row sm:items-start sm:justify-between">
              <div className="min-w-0">
                <h2 className="font-medium text-foreground">{item.title}</h2>
                <p className="mt-1 font-mono text-[11px] uppercase tracking-[0.06em] text-muted-foreground">
                  {item.topic} · {item.type} · {formatDate(item.createdAt)}
                </p>
                {item.reviewerNote ? (
                  <p className="mt-3 max-w-[70ch] border-l-2 border-border pl-3 text-sm leading-relaxed text-body">
                    <span className="font-medium text-foreground">Reviewer note: </span>
                    {item.reviewerNote}
                  </p>
                ) : null}
              </div>
              <span
                className={`shrink-0 rounded-md border px-2 py-1 font-mono text-[10px] uppercase tracking-[0.08em] ${STATUS_CLASS[item.status]}`}
              >
                {STATUS_LABEL[item.status]}
              </span>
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
