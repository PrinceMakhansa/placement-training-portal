import { useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import { CaretLeft, CaretRight, Check, X } from "@phosphor-icons/react";
import { AppShell } from "@/shared/layout/AppShell";
import { Button } from "@/shared/ui/button";
import { Input } from "@/shared/ui/input";
import { Label } from "@/shared/ui/label";
import { cn } from "@/shared/lib/utils";
import { toApiError } from "@/shared/api/errors";
import { useAdminStore } from "@/features/admin/stores/useAdminStore";
import { AdminNav } from "@/features/admin/components/AdminNav";
import type { AdminQuestion } from "@/features/admin/types";
import { fetchAdminContributions, reviewContribution } from "../api";
import type { AdminContribution, ContributionStatus } from "../types";

const FILTERS: Array<{ value: ContributionStatus | "all"; label: string }> = [
  { value: "pending", label: "Pending" },
  { value: "approved", label: "Approved" },
  { value: "rejected", label: "Rejected" },
  { value: "all", label: "All" },
];

function QuestionPreview({ question }: { question: AdminQuestion }) {
  return (
    <div className="mt-4 rounded-xl border border-border bg-card p-5">
      <p className="font-mono text-[10px] uppercase tracking-[0.08em] text-muted-foreground">
        {question.type} · {question.topic} · {question.difficulty}
      </p>
      <p className="mt-2 whitespace-pre-wrap text-sm leading-relaxed text-foreground">
        {question.statement}
      </p>
      {question.type === "mcq" && question.options ? (
        <ul className="mt-4 space-y-1.5">
          {question.options.map((option, index) => (
            <li
              key={index}
              className={cn(
                "rounded-md border px-3 py-2 text-sm",
                index === question.correctOptionIndex
                  ? "border-primary bg-primary/5 text-primary"
                  : "border-border text-body"
              )}
            >
              <span className="mr-2 font-mono text-[11px]">
                {String.fromCharCode(65 + index)}.
              </span>
              {option}
            </li>
          ))}
        </ul>
      ) : null}
      {question.type === "coding" && question.testCases ? (
        <div className="mt-4 space-y-2">
          {question.testCases.map((testCase, index) => (
            <div key={index} className="rounded-md border border-border p-3 font-mono text-[11px]">
              <p className="text-muted-foreground">Sample {index + 1}</p>
              <p className="mt-1 whitespace-pre-wrap text-foreground">in: {testCase.input}</p>
              <p className="whitespace-pre-wrap text-foreground">out: {testCase.expectedOutput}</p>
            </div>
          ))}
        </div>
      ) : null}
      {question.type === "interview-prompt" && question.expectedPoints ? (
        <ul className="mt-4 list-inside list-disc space-y-1 text-sm text-body">
          {question.expectedPoints.map((point, index) => (
            <li key={index}>{point}</li>
          ))}
        </ul>
      ) : null}
    </div>
  );
}

export function AdminContributionsPage() {
  const navigate = useNavigate();
  const isAuthenticated = useAdminStore((state) => state.isAuthenticated);

  const [status, setStatus] = useState<ContributionStatus | "all">("pending");
  const [page, setPage] = useState(1);
  const [items, setItems] = useState<AdminContribution[]>([]);
  const [total, setTotal] = useState(0);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [notes, setNotes] = useState<Record<number, string>>({});
  const [actingOn, setActingOn] = useState<number | null>(null);
  const [refreshKey, setRefreshKey] = useState(0);
  const pageSize = 15;

  useEffect(() => {
    if (!isAuthenticated) navigate("/admin/login?expired=1", { replace: true });
  }, [isAuthenticated, navigate]);

  useEffect(() => {
    if (!isAuthenticated) return;
    let cancelled = false;
    setIsLoading(true);

    fetchAdminContributions(status, page, pageSize)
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
  }, [isAuthenticated, status, page, refreshKey]);

  async function handleReview(id: number, action: "approve" | "reject") {
    setActingOn(id);
    setError(null);
    try {
      await reviewContribution(id, action, notes[id]?.trim() || undefined);
      setRefreshKey((key) => key + 1);
    } catch (err: unknown) {
      setError(toApiError(err).message);
    } finally {
      setActingOn(null);
    }
  }

  const totalPages = Math.max(1, Math.ceil(total / pageSize));

  return (
    <AppShell className="max-w-[1120px] py-10 space-y-6">
      <AdminNav current="contributions" refreshKey={refreshKey} />

      <div>
        <h1 className="mt-2 font-serif text-3xl font-normal text-foreground">
          Contribution queue
        </h1>
        <p className="mt-1 text-sm text-muted-foreground">
          Approve a question to add it to the pool, or reject it with a note the submitter can see.
        </p>
      </div>

      <div className="flex flex-wrap items-center gap-2">
        {FILTERS.map((filter) => (
          <button
            key={filter.value}
            type="button"
            onClick={() => {
              setStatus(filter.value);
              setPage(1);
            }}
            className={cn(
              "rounded-full border px-3 py-1 font-mono text-[10px] uppercase tracking-[0.08em] transition-colors",
              status === filter.value
                ? "border-foreground bg-foreground text-background"
                : "border-border bg-card text-muted-foreground hover:text-foreground"
            )}
          >
            {filter.label}
          </button>
        ))}
      </div>

      {error ? <p className="text-sm text-danger">{error}</p> : null}
      {isLoading ? (
        <p className="font-mono text-[11px] uppercase tracking-[0.08em] text-muted-foreground">
          Loading…
        </p>
      ) : items.length === 0 ? (
        <div className="rounded-xl border border-border bg-card px-6 py-14 text-center">
          <p className="font-serif text-xl text-foreground">Queue is clear</p>
          <p className="mt-2 text-sm text-muted-foreground">
            No {status === "all" ? "" : status} contributions to review.
          </p>
        </div>
      ) : (
        <div className="space-y-6">
          {items.map((item) => (
            <article key={item.id} className="rounded-xl border border-border bg-card p-5 sm:p-6">
              <div className="flex flex-wrap items-start justify-between gap-3">
                <div>
                  <h2 className="font-medium text-foreground">{item.question.title}</h2>
                  <p className="mt-1 font-mono text-[11px] uppercase tracking-[0.06em] text-muted-foreground">
                    by {item.submitterNickname} · {new Date(item.createdAt).toLocaleString()}
                  </p>
                </div>
                <span className="rounded-md border border-border bg-secondary px-2 py-1 font-mono text-[10px] uppercase tracking-[0.08em] text-muted-foreground">
                  {item.status}
                </span>
              </div>

              <QuestionPreview question={item.question} />

              {item.status === "pending" ? (
                <div className="mt-5 border-t border-border pt-5">
                  <div className="space-y-2">
                    <Label htmlFor={`note-${item.id}`}>Reviewer note (required to reject)</Label>
                    <Input
                      id={`note-${item.id}`}
                      value={notes[item.id] ?? ""}
                      onChange={(event) =>
                        setNotes((current) => ({ ...current, [item.id]: event.target.value }))
                      }
                      placeholder="What should the submitter change?"
                      maxLength={500}
                    />
                  </div>
                  <div className="mt-4 flex gap-2">
                    <Button
                      size="sm"
                      disabled={actingOn === item.id}
                      onClick={() => handleReview(item.id, "approve")}
                    >
                      <Check /> Approve
                    </Button>
                    <Button
                      size="sm"
                      variant="outline"
                      disabled={actingOn === item.id}
                      onClick={() => handleReview(item.id, "reject")}
                    >
                      <X /> Reject
                    </Button>
                  </div>
                </div>
              ) : null}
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
