import { useEffect, useMemo, useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import {
  ArrowRight,
  CheckCircle,
  ClipboardText,
  Flag,
  ListChecks,
  Plus,
  SpinnerGap,
  UploadSimple,
  WarningCircle,
} from "@phosphor-icons/react";
import { AppShell } from "@/shared/layout/AppShell";
import { Button } from "@/shared/ui/button";
import { TOPIC_LABEL, type Topic } from "@/shared/lib/topics";
import { useAdminStore } from "../stores/useAdminStore";
import { AdminNav } from "../components/AdminNav";
import { fetchAdminQuestions } from "../api";
import { fetchAdminReports } from "@/features/reports/api";
import type { AdminQuestion, AdminQuestionQueryParams } from "../types";
import type { AdminQuestionReport } from "@/features/reports/types";

function formatCount(value: number | null) {
  return value === null ? "—" : String(value);
}

export function AdminOverviewPage() {
  const navigate = useNavigate();
  const isAuthenticated = useAdminStore((state) => state.isAuthenticated);

  const [approved, setApproved] = useState<number | null>(null);
  const [pending, setPending] = useState<number | null>(null);
  const [rejected, setRejected] = useState<number | null>(null);
  const [openReports, setOpenReports] = useState<number | null>(null);
  const [recentQuestions, setRecentQuestions] = useState<AdminQuestion[]>([]);
  const [recentReports, setRecentReports] = useState<AdminQuestionReport[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!isAuthenticated) {
      navigate("/admin/login?expired=1", { replace: true });
    }
  }, [isAuthenticated, navigate]);

  useEffect(() => {
    if (!isAuthenticated) return;

    let cancelled = false;
    setIsLoading(true);

    const questionTotal = (params: AdminQuestionQueryParams) =>
      fetchAdminQuestions({ ...params, page: 1, pageSize: 1 }).then((response) => response.meta.total);

    Promise.all([
      questionTotal({ status: "approved" }),
      questionTotal({ status: "pending" }),
      questionTotal({ status: "rejected" }),
      fetchAdminReports({ status: "open", page: 1, pageSize: 5 }),
      fetchAdminQuestions({ page: 1, pageSize: 5 }),
    ])
      .then(([approvedCount, pendingCount, rejectedCount, reports, questions]) => {
        if (cancelled) return;
        setApproved(approvedCount);
        setPending(pendingCount);
        setRejected(rejectedCount);
        setOpenReports(reports.meta.total);
        setRecentReports(reports.data);
        setRecentQuestions(questions.data);
        setError(null);
      })
      .catch((err: unknown) => {
        if (!cancelled) {
          setError(err instanceof Error ? err.message : "Could not load the admin overview.");
        }
      })
      .finally(() => {
        if (!cancelled) setIsLoading(false);
      });

    return () => {
      cancelled = true;
    };
  }, [isAuthenticated]);

  const stats = useMemo(
    () => [
      { label: "Approved", value: approved, icon: CheckCircle, tone: "text-success" },
      { label: "Pending review", value: pending, icon: ClipboardText, tone: "text-warning" },
      { label: "Rejected", value: rejected, icon: ListChecks, tone: "text-danger" },
      { label: "Open reports", value: openReports, icon: Flag, tone: "text-danger" },
    ],
    [approved, pending, rejected, openReports],
  );

  if (isLoading) {
    return (
      <AppShell className="flex min-h-[60vh] items-center justify-center">
        <SpinnerGap weight="bold" className="size-8 animate-spin text-muted-foreground" />
      </AppShell>
    );
  }

  return (
    <AppShell className="max-w-[1200px] py-10 space-y-6">
      <AdminNav current="overview" />
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div>
          <p className="font-mono text-[11px] uppercase text-primary">Admin command center</p>
          <h1 className="mt-2 font-serif text-4xl leading-[0.98] tracking-[-0.025em] text-foreground sm:text-5xl">
            What needs attention?
          </h1>
          <p className="mt-3 max-w-xl text-sm leading-relaxed text-muted-foreground">
            A quick operational view of the question bank: what is live, what needs review, and what students are flagging.
          </p>
        </div>
      </div>

      {error && (
        <div className="flex items-center gap-2 rounded-lg border border-danger/25 bg-danger-bg px-4 py-3 text-sm text-danger">
          <WarningCircle weight="bold" className="size-5 shrink-0" />
          {error}
        </div>
      )}

      <div className="grid grid-cols-2 gap-3 lg:grid-cols-4">
        {stats.map((stat) => (
          <div key={stat.label} className="rounded-xl border border-border bg-card p-4">
            <stat.icon weight="bold" className={`size-5 ${stat.tone}`} />
            <p className="mt-4 font-mono text-3xl font-semibold text-foreground tabular-nums">
              {formatCount(stat.value)}
            </p>
            <p className="mt-1 font-mono text-[10px] uppercase text-muted-foreground">{stat.label}</p>
          </div>
        ))}
      </div>

      <div className="grid gap-4 lg:grid-cols-[1.1fr_0.9fr]">
        <section className="rounded-2xl border border-border bg-card p-5">
          <div className="flex items-center justify-between gap-3 border-b border-border pb-4">
            <div>
              <p className="font-mono text-[10px] uppercase text-muted-foreground">Needs attention</p>
              <h2 className="mt-1 font-serif text-xl text-foreground">Open student reports</h2>
            </div>
            <Button asChild variant="outline" size="sm">
              <Link to="/admin/reports">
                Review all
                <ArrowRight weight="bold" />
              </Link>
            </Button>
          </div>
          <div className="divide-y divide-border">
            {recentReports.length === 0 ? (
              <div className="py-10 text-center text-sm text-muted-foreground">
                Nothing open. The bank is breathing easy.
              </div>
            ) : recentReports.map((report) => (
              <div key={report.id} className="flex items-start gap-3 py-4">
                <Flag weight="bold" className="mt-0.5 size-4 shrink-0 text-danger" />
                <div className="min-w-0 flex-1">
                  <p className="truncate text-sm font-medium text-foreground">{report.questionTitle}</p>
                  <p className="mt-1 font-mono text-[10px] uppercase text-muted-foreground">
                    {TOPIC_LABEL[report.questionTopic as Topic] ?? report.questionTopic} · {report.reason.replace(/-/g, " ")}
                  </p>
                  {report.details && <p className="mt-1 line-clamp-2 text-xs text-muted-foreground">{report.details}</p>}
                </div>
              </div>
            ))}
          </div>
        </section>

        <section className="rounded-2xl border border-border bg-card p-5">
          <div className="flex items-center justify-between gap-3 border-b border-border pb-4">
            <div>
              <p className="font-mono text-[10px] uppercase text-muted-foreground">Fast actions</p>
              <h2 className="mt-1 font-serif text-xl text-foreground">Keep the bank moving</h2>
            </div>
          </div>
          <div className="mt-4 grid gap-2">
            <Button asChild className="justify-between">
              <Link to="/admin/questions">
                <span className="inline-flex items-center gap-2"><Plus weight="bold" />Add question</span>
                <ArrowRight weight="bold" />
              </Link>
            </Button>
            <Button asChild variant="outline" className="justify-between">
              <Link to="/admin/questions">
                <span className="inline-flex items-center gap-2"><UploadSimple weight="bold" />Bulk import</span>
                <ArrowRight weight="bold" />
              </Link>
            </Button>
            <Button asChild variant="outline" className="justify-between">
              <Link to="/admin/reports">
                <span className="inline-flex items-center gap-2"><Flag weight="bold" />Triage reports</span>
                <ArrowRight weight="bold" />
              </Link>
            </Button>
          </div>
          <div className="mt-5 border-t border-border pt-4">
            <p className="font-mono text-[10px] uppercase text-muted-foreground">Latest questions</p>
            <div className="mt-2 divide-y divide-border">
              {recentQuestions.slice(0, 4).map((question) => (
                <div key={question.id} className="py-2">
                  <p className="truncate text-xs font-medium text-foreground">{question.title}</p>
                  <p className="mt-1 font-mono text-[9px] uppercase text-muted-foreground">
                    {TOPIC_LABEL[question.topic as Topic] ?? question.topic} · {question.type} · {question.status}
                  </p>
                </div>
              ))}
            </div>
          </div>
        </section>
      </div>
    </AppShell>
  );
}
