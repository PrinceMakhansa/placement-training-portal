import { useEffect, useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import {
  ArrowLeft,
  CaretLeft,
  CaretRight,
  Flag,
  SignOut,
  SpinnerGap,
  WarningCircle,
} from "@phosphor-icons/react";
import { AppShell } from "@/shared/layout/AppShell";
import { Button } from "@/shared/ui/button";
import { cn } from "@/shared/lib/utils";
import { toApiError } from "@/shared/api/errors";
import { TOPIC_LABEL, type Topic } from "@/shared/lib/topics";
import { useAdminStore } from "../stores/useAdminStore";
import { fetchAdminReports, updateReportStatus } from "@/features/reports/api";
import type { AdminQuestionReport } from "@/features/reports/types";

const STATUS_FILTERS = [
  { value: "open", label: "Open" },
  { value: "resolved", label: "Resolved" },
  { value: "dismissed", label: "Dismissed" },
  { value: "all", label: "All" },
];

const REASON_LABEL: Record<string, string> = {
  "wrong-answer": "Wrong answer",
  typo: "Typo",
  ambiguous: "Ambiguous",
  duplicate: "Duplicate",
  other: "Other",
};

function formatDate(value: string) {
  return new Date(value).toLocaleString(undefined, {
    month: "short",
    day: "numeric",
    hour: "2-digit",
    minute: "2-digit",
  });
}

export function AdminReportsPage() {
  const navigate = useNavigate();
  const isAuthenticated = useAdminStore((state) => state.isAuthenticated);
  const logout = useAdminStore((state) => state.logout);

  const [status, setStatus] = useState("open");
  const [page, setPage] = useState(1);
  const [reports, setReports] = useState<AdminQuestionReport[]>([]);
  const [total, setTotal] = useState(0);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [actingOn, setActingOn] = useState<number | null>(null);
  const [refreshKey, setRefreshKey] = useState(0);

  const pageSize = 15;

  useEffect(() => {
    if (!isAuthenticated) {
      navigate("/admin/login", { replace: true });
    }
  }, [isAuthenticated, navigate]);

  useEffect(() => {
    if (!isAuthenticated) return;

    let cancelled = false;
    setIsLoading(true);

    fetchAdminReports({ status, page, pageSize })
      .then((response) => {
        if (cancelled) return;
        setReports(response.data);
        setTotal(response.meta.total);
        setError(null);

        const lastPage = Math.max(1, Math.ceil(response.meta.total / pageSize));
        if (page > lastPage) {
          setPage(lastPage);
        }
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

  async function handleStatusChange(reportId: number, nextStatus: "resolved" | "dismissed") {
    setActingOn(reportId);
    setError(null);

    try {
      await updateReportStatus(reportId, nextStatus);
      setRefreshKey((key) => key + 1);
    } catch (err: unknown) {
      setError(toApiError(err).message);
    } finally {
      setActingOn(null);
    }
  }

  const totalPages = Math.max(1, Math.ceil(total / pageSize));

  return (
    <AppShell className="max-w-[1120px] py-10 space-y-8">
      <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <Link
            to="/admin/questions"
            className="inline-flex items-center gap-1.5 font-mono text-[11px] uppercase tracking-[0.1em] text-muted-foreground transition-colors hover:text-foreground"
          >
            <ArrowLeft weight="bold" className="size-3.5" />
            Question bank
          </Link>
          <h1 className="mt-2 font-serif text-3xl font-normal text-foreground">Report queue</h1>
          <p className="text-sm text-muted-foreground">
            Triage what students flagged. Resolving clears the report; the question stays live.
          </p>
        </div>
        <Button
          variant="ghost"
          size="sm"
          onClick={logout}
          className="self-start text-muted-foreground hover:text-foreground"
        >
          <SignOut weight="bold" className="mr-1 size-4" />
          Sign Out
        </Button>
      </div>

      <div className="flex flex-wrap items-center gap-2">
        {STATUS_FILTERS.map((filter) => (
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
                : "border-border bg-card text-muted-foreground hover:text-foreground",
            )}
          >
            {filter.label}
          </button>
        ))}
        <span className="ml-auto font-mono text-[10px] uppercase tracking-[0.08em] text-muted-foreground">
          {total} report{total === 1 ? "" : "s"}
        </span>
      </div>

      {error && (
        <div className="rounded-lg border border-danger/25 bg-danger-bg px-4 py-3">
          <p className="flex items-center gap-2 text-xs text-danger">
            <WarningCircle weight="bold" className="size-4" />
            {error}
          </p>
        </div>
      )}

      <div className="overflow-x-auto rounded-xl border border-border bg-card">
        <table className="w-full border-collapse text-left">
          <thead>
            <tr className="border-b border-border bg-muted/30">
              {["Reason", "Question", "Reported by", "When", "Status", ""].map((heading) => (
                <th
                  key={heading}
                  className="px-4 py-2.5 font-mono text-[10px] uppercase tracking-[0.1em] text-muted-foreground"
                >
                  {heading}
                </th>
              ))}
            </tr>
          </thead>
          <tbody>
            {isLoading && reports.length === 0 && (
              <tr>
                <td colSpan={6} className="px-4 py-14 text-center">
                  <SpinnerGap className="mx-auto size-6 animate-spin text-muted-foreground" />
                </td>
              </tr>
            )}
            {!isLoading && reports.length === 0 && (
              <tr>
                <td colSpan={6} className="px-4 py-14 text-center">
                  <Flag weight="bold" className="mx-auto size-7 text-muted-foreground" />
                  <p className="mt-3 text-sm text-muted-foreground">
                    Nothing in this part of the queue.
                  </p>
                </td>
              </tr>
            )}
            {reports.map((report) => (
              <tr
                key={report.id}
                className="border-b border-border/70 align-top last:border-b-0 hover:bg-muted/20"
              >
                <td className="px-4 py-3">
                  <span className="rounded-full bg-danger-bg px-2 py-0.5 font-mono text-[10px] uppercase tracking-[0.06em] text-danger">
                    {REASON_LABEL[report.reason] ?? report.reason}
                  </span>
                </td>
                <td className="max-w-[280px] px-4 py-3">
                  <p className="truncate text-sm text-foreground">{report.questionTitle}</p>
                  <p className="mt-0.5 font-mono text-[10px] uppercase tracking-[0.06em] text-muted-foreground">
                    {TOPIC_LABEL[report.questionTopic as Topic] ?? report.questionTopic} ·{" "}
                    {report.questionStatus}
                  </p>
                  {report.details && (
                    <p className="mt-1 line-clamp-2 text-xs text-muted-foreground">
                      {report.details}
                    </p>
                  )}
                </td>
                <td className="px-4 py-3 font-mono text-xs text-muted-foreground">
                  {report.reporterNickname}
                </td>
                <td className="px-4 py-3 font-mono text-xs text-muted-foreground">
                  {formatDate(report.createdAt)}
                </td>
                <td className="px-4 py-3">
                  <span
                    className={cn(
                      "rounded-full px-2 py-0.5 font-mono text-[10px] uppercase tracking-[0.06em]",
                      report.status === "open" && "bg-warning-bg text-warning",
                      report.status === "resolved" && "bg-success-bg text-success",
                      report.status === "dismissed" && "bg-muted text-muted-foreground",
                    )}
                  >
                    {report.status}
                  </span>
                </td>
                <td className="px-4 py-3">
                  {report.status === "open" ? (
                    <div className="flex justify-end gap-1.5">
                      <Button
                        size="xs"
                        variant="outline"
                        disabled={actingOn === report.id}
                        onClick={() => handleStatusChange(report.id, "resolved")}
                      >
                        Resolve
                      </Button>
                      <Button
                        size="xs"
                        variant="ghost"
                        disabled={actingOn === report.id}
                        onClick={() => handleStatusChange(report.id, "dismissed")}
                      >
                        Dismiss
                      </Button>
                    </div>
                  ) : (
                    <p className="text-right font-mono text-[10px] uppercase tracking-[0.06em] text-muted-foreground">
                      {report.resolvedAt ? formatDate(report.resolvedAt) : "—"}
                    </p>
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <div className="flex items-center justify-between">
        <p className="font-mono text-[10px] uppercase tracking-[0.08em] text-muted-foreground">
          Page {page} of {totalPages}
        </p>
        <div className="flex gap-2">
          <Button
            variant="outline"
            size="sm"
            disabled={page <= 1 || isLoading}
            onClick={() => setPage((current) => Math.max(1, current - 1))}
          >
            <CaretLeft weight="bold" />
            Previous
          </Button>
          <Button
            variant="outline"
            size="sm"
            disabled={page >= totalPages || isLoading}
            onClick={() => setPage((current) => current + 1)}
          >
            Next
            <CaretRight weight="bold" />
          </Button>
        </div>
      </div>
    </AppShell>
  );
}
