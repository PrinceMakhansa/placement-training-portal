import { useEffect, useMemo, useState } from "react";
import { Link } from "react-router-dom";
import {
  ArrowRight,
  ChartLineUp,
  ClipboardText,
  SpinnerGap,
  Target,
  Trophy,
  WarningCircle,
} from "@phosphor-icons/react";
import {
  Bar,
  BarChart,
  CartesianGrid,
  Line,
  LineChart,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from "recharts";
import { AppShell } from "@/shared/layout/AppShell";
import { Button } from "@/shared/ui/button";
import { toApiError } from "@/shared/api/errors";
import { TOPIC_LABEL, type Topic } from "@/shared/lib/topics";
import { fetchMyAttempts, fetchMyStats } from "../api";
import type { AttemptHistoryItem, MeStats } from "../types";

function formatDate(value: string | null) {
  if (!value) return "—";
  return new Date(value).toLocaleDateString(undefined, {
    month: "short",
    day: "numeric",
  });
}

function percentOf(item: AttemptHistoryItem) {
  if (!item.maxScore || item.score === null) return 0;
  return Math.round((item.score / item.maxScore) * 100);
}

export function DashboardPage() {
  const [stats, setStats] = useState<MeStats | null>(null);
  const [attempts, setAttempts] = useState<AttemptHistoryItem[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let cancelled = false;
    setIsLoading(true);

    Promise.all([fetchMyStats(), fetchMyAttempts(1, 10)])
      .then(([statsData, history]) => {
        if (cancelled) return;
        setStats(statsData);
        setAttempts(history.items);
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
  }, []);

  const topicData = useMemo(
    () =>
      (stats?.perTopic ?? []).map((topic) => ({
        topic: TOPIC_LABEL[topic.topic as Topic] ?? topic.topic,
        accuracy: topic.accuracyPercent,
        attempted: topic.attempted,
      })),
    [stats],
  );

  const weakestTopic = useMemo(
    () =>
      [...(stats?.perTopic ?? [])]
        .filter((topic) => topic.attempted > 0)
        .sort((a, b) => a.accuracyPercent - b.accuracyPercent || b.attempted - a.attempted)[0] ?? null,
    [stats?.perTopic],
  );

  const trendData = useMemo(
    () =>
      [...(stats?.recentAttempts ?? [])]
        .reverse()
        .map((attempt, index) => ({
          label: formatDate(attempt.submittedAt),
          attempt: index + 1,
          percent: percentOf(attempt),
        })),
    [stats],
  );

  if (isLoading) {
    return (
      <AppShell className="flex min-h-[60vh] flex-col items-center justify-center">
        <SpinnerGap className="size-8 animate-spin text-muted-foreground" />
        <p className="mt-4 font-mono text-sm text-muted-foreground">Crunching your attempts...</p>
      </AppShell>
    );
  }

  if (error || !stats) {
    return (
      <AppShell className="flex min-h-[60vh] flex-col items-center justify-center text-center">
        <WarningCircle weight="bold" className="size-10 text-danger" />
        <h1 className="mt-4 font-serif text-2xl text-foreground">Dashboard unavailable</h1>
        <p className="mt-2 max-w-md text-sm text-muted-foreground">
          {error ?? "Could not load your stats."}
        </p>
        <Button className="mt-6" onClick={() => window.location.reload()}>
          Retry
        </Button>
      </AppShell>
    );
  }

  const hasAttempts = stats.attemptsTotal > 0;

  return (
    <AppShell>
      <p className="font-mono text-[11px] uppercase tracking-[0.12em] text-muted-foreground">
        Practice · dashboard
      </p>
      <div className="mt-2 flex flex-wrap items-end justify-between gap-4">
        <h1 className="font-serif text-3xl leading-tight tracking-[-0.02em] text-foreground sm:text-4xl">
          Where you stand
        </h1>
        <Button asChild>
          <Link to="/tests/new">
            Start a test
            <ArrowRight weight="bold" />
          </Link>
        </Button>
      </div>
      <p className="mt-3 max-w-xl text-sm leading-relaxed text-muted-foreground">
        Every submitted attempt, aggregated by topic. In-progress and abandoned attempts stay out
        of the numbers.
      </p>

      {!hasAttempts ? (
        <div className="mt-12 rounded-xl border border-border bg-card px-6 py-14 text-center">
          <span className="mx-auto flex size-10 items-center justify-center rounded-lg bg-success-bg text-success">
            <Target weight="bold" className="size-5" />
          </span>
          <h2 className="mt-4 font-serif text-xl text-foreground">No attempts yet</h2>
          <p className="mx-auto mt-2 max-w-sm text-sm text-muted-foreground">
            Finish one test and your score, topic accuracy and trend line will appear here.
          </p>
          <Button asChild className="mt-6">
            <Link to="/tests/new">Configure your first test</Link>
          </Button>
        </div>
      ) : (
        <>
          <div className="mt-8 grid grid-cols-2 gap-3 sm:grid-cols-3 lg:grid-cols-5">
            {[
              { label: "Attempts", value: stats.attemptsTotal, icon: ClipboardText },
              { label: "Avg score", value: `${stats.avgScorePercent}%`, icon: ChartLineUp },
              { label: "Best score", value: `${stats.bestScorePercent}%`, icon: Trophy },
              { label: "Answered", value: stats.questionsAnswered, icon: Target },
              { label: "Correct", value: stats.correctCount, icon: Target },
            ].map((card) => (
              <div key={card.label} className="rounded-xl border border-border bg-card p-4">
                <div className="flex items-center gap-2 text-muted-foreground">
                  <card.icon weight="bold" className="size-3.5" />
                  <span className="font-mono text-[10px] uppercase tracking-[0.1em]">
                    {card.label}
                  </span>
                </div>
                <p className="mt-3 font-mono text-2xl font-semibold text-foreground">{card.value}</p>
              </div>
            ))}
          </div>

          <div className="mt-4 grid gap-4 lg:grid-cols-2">
            <section className="rounded-xl border border-border bg-card p-5 sm:p-6">
              <h2 className="font-serif text-lg text-foreground">Accuracy by topic</h2>
              <p className="mt-1 text-xs text-muted-foreground">
                Correct answers over questions attempted in each topic.
              </p>
              <div className="mt-4 h-64">
                {topicData.length > 0 ? (
                  <ResponsiveContainer width="100%" height="100%">
                    <BarChart data={topicData} layout="vertical" margin={{ left: 4, right: 16 }}>
                      <CartesianGrid horizontal={false} stroke="var(--border)" />
                      <XAxis
                        type="number"
                        domain={[0, 100]}
                        tick={{ fontSize: 10, fill: "var(--muted-foreground)" }}
                        axisLine={false}
                        tickLine={false}
                        unit="%"
                      />
                      <YAxis
                        type="category"
                        dataKey="topic"
                        width={92}
                        tick={{ fontSize: 11, fill: "var(--foreground)" }}
                        axisLine={false}
                        tickLine={false}
                      />
                      <Tooltip
                        cursor={{ fill: "var(--muted)" }}
                        contentStyle={{
                          borderRadius: 8,
                          border: "1px solid var(--border)",
                          fontSize: 12,
                        }}
                        formatter={(value) => [`${value}%`, "Accuracy"]}
                      />
                      <Bar dataKey="accuracy" fill="var(--success)" radius={[0, 4, 4, 0]} barSize={14} />
                    </BarChart>
                  </ResponsiveContainer>
                ) : (
                  <p className="pt-10 text-center text-sm text-muted-foreground">
                    Answer a few questions to build this chart.
                  </p>
                )}
              </div>
            </section>

            <section className="rounded-xl border border-border bg-card p-5 sm:p-6">
              <h2 className="font-serif text-lg text-foreground">Score trend</h2>
              <p className="mt-1 text-xs text-muted-foreground">
                Percent scored across your last ten submitted attempts.
              </p>
              <div className="mt-4 h-64">
                {trendData.length > 0 ? (
                  <ResponsiveContainer width="100%" height="100%">
                    <LineChart data={trendData} margin={{ left: -18, right: 12, top: 8 }}>
                      <CartesianGrid vertical={false} stroke="var(--border)" />
                      <XAxis
                        dataKey="label"
                        tick={{ fontSize: 10, fill: "var(--muted-foreground)" }}
                        axisLine={false}
                        tickLine={false}
                      />
                      <YAxis
                        domain={[0, 100]}
                        tick={{ fontSize: 10, fill: "var(--muted-foreground)" }}
                        axisLine={false}
                        tickLine={false}
                        unit="%"
                      />
                      <Tooltip
                        contentStyle={{
                          borderRadius: 8,
                          border: "1px solid var(--border)",
                          fontSize: 12,
                        }}
                        formatter={(value) => [`${value}%`, "Score"]}
                      />
                      <Line
                        type="monotone"
                        dataKey="percent"
                        stroke="var(--foreground)"
                        strokeWidth={2}
                        dot={{ r: 3, fill: "var(--foreground)" }}
                        activeDot={{ r: 4 }}
                      />
                    </LineChart>
                  </ResponsiveContainer>
                ) : (
                  <p className="pt-10 text-center text-sm text-muted-foreground">
                    Your trend appears after the first submitted attempt.
                  </p>
                )}
              </div>
            </section>
          </div>

          {weakestTopic && (
            <section className="mt-4 flex flex-wrap items-center justify-between gap-3 rounded-xl border border-warning/30 bg-warning-bg px-4 py-3">
              <div>
                <p className="font-mono text-[11px] uppercase text-warning">Focus next</p>
                <p className="mt-1 text-sm text-warning">
                  Weakest topic: {TOPIC_LABEL[weakestTopic.topic as Topic] ?? weakestTopic.topic} - {weakestTopic.accuracyPercent}% accuracy
                </p>
              </div>
              <Button asChild size="sm" variant="outline" className="border-warning/30 bg-transparent text-warning hover:bg-warning/10 hover:text-warning">
                <Link to={`/tests/new?topics=${encodeURIComponent(weakestTopic.topic)}`}>
                  Practice this topic
                  <ArrowRight weight="bold" />
                </Link>
              </Button>
            </section>
          )}

          <section className="mt-8">
            <div className="flex items-baseline justify-between">
              <h2 className="font-serif text-xl text-foreground">Attempt history</h2>
              <p className="font-mono text-[11px] uppercase tracking-[0.08em] text-muted-foreground">
                Last {attempts.length} of {stats.attemptsTotal}
              </p>
            </div>
            <div className="mt-4 overflow-x-auto rounded-xl border border-border bg-card">
              <table className="w-full border-collapse text-left">
                <thead>
                  <tr className="border-b border-border bg-muted/30">
                    {["Date", "Topics", "Mode", "Score", "Time", "Flag"].map((heading) => (
                      <th
                        key={heading}
                        className="px-4 py-2.5 font-mono text-[10px] uppercase tracking-[0.1em] text-muted-foreground"
                      >
                        {heading}
                      </th>
                    ))}
                    <th className="px-4 py-2.5" />
                  </tr>
                </thead>
                <tbody>
                  {attempts.map((attempt) => (
                    <tr
                      key={attempt.id}
                      className="border-b border-border/70 last:border-b-0 hover:bg-muted/20"
                    >
                      <td className="px-4 py-3 font-mono text-xs text-foreground">
                        {formatDate(attempt.submittedAt)}
                      </td>
                      <td className="px-4 py-3">
                        <div className="flex flex-wrap gap-1">
                          {attempt.testTopics.map((topic) => (
                            <span
                              key={topic}
                              className="rounded-full bg-muted/60 px-2 py-0.5 font-mono text-[10px] uppercase tracking-[0.06em] text-muted-foreground"
                            >
                              {TOPIC_LABEL[topic as Topic] ?? topic}
                            </span>
                          ))}
                        </div>
                      </td>
                      <td className="px-4 py-3 font-mono text-xs capitalize text-muted-foreground">
                        {attempt.mode}
                      </td>
                      <td className="px-4 py-3 font-mono text-xs text-foreground">
                        {attempt.score ?? 0}/{attempt.maxScore ?? 0}
                        <span className="ml-1.5 text-muted-foreground">({percentOf(attempt)}%)</span>
                      </td>
                      <td className="px-4 py-3 font-mono text-xs text-muted-foreground">
                        {attempt.timeTakenMinutes !== null ? `${attempt.timeTakenMinutes} min` : "—"}
                      </td>
                      <td className="px-4 py-3">
                        {attempt.flagged && (
                          <span className="rounded-full bg-danger-bg px-2 py-0.5 font-mono text-[10px] uppercase tracking-[0.06em] text-danger">
                            flagged
                          </span>
                        )}
                      </td>
                      <td className="px-4 py-3 text-right">
                        <Link
                          to={`/attempts/${attempt.id}/results`}
                          className="font-mono text-[11px] uppercase tracking-[0.08em] text-muted-foreground underline-offset-4 hover:text-foreground hover:underline"
                        >
                          Review
                        </Link>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </section>
        </>
      )}
    </AppShell>
  );
}
