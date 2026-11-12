import { useEffect, useRef, useState } from "react";
import { Link } from "react-router-dom";
import {
  ArrowUp,
  ArrowDown,
  Broadcast,
  SpinnerGap,
  Trophy,
  WarningCircle,
} from "@phosphor-icons/react";
import { HubConnectionBuilder, type HubConnection } from "@microsoft/signalr";
import { AppShell } from "@/shared/layout/AppShell";
import { Button } from "@/shared/ui/button";
import { cn } from "@/shared/lib/utils";
import { toApiError } from "@/shared/api/errors";
import { ALL_TOPICS, TOPIC_LABEL, type Topic } from "@/shared/lib/topics";
import { useSessionStore } from "@/features/session/stores/useSessionStore";
import { AuthRequiredGate } from "@/features/session/components/AuthRequiredGate";
import { fetchLeaderboard } from "../api";
import { useLeaderboardLiveStore } from "../store";
import type {
  ActivityItem,
  LeaderboardFilter,
  LeaderboardMode,
  LeaderboardPeriod,
  LeaderboardResponse,
  LeaderboardUpdate,
  LiveStatus,
} from "../types";

const PERIODS: { value: LeaderboardPeriod; label: string }[] = [
  { value: "all", label: "All time" },
  { value: "week", label: "This week" },
  { value: "today", label: "Today" },
];

const MODES: { value: LeaderboardMode; label: string }[] = [
  { value: "all", label: "Every mode" },
  { value: "normal", label: "Normal" },
  { value: "strict", label: "Strict" },
];

function formatWhen(value: string) {
  const date = new Date(value);
  return date.toLocaleString(undefined, {
    month: "short",
    day: "numeric",
    hour: "2-digit",
    minute: "2-digit",
  });
}

function leaderboardHubUrl() {
  const base = import.meta.env.VITE_API_BASE_URL as string | undefined;

  if (base && /^https?:\/\//i.test(base)) {
    return `${new URL(base).origin}/hubs/leaderboard`;
  }

  return "/hubs/leaderboard";
}

function relativeWhen(value: string) {
  const diffMs = Date.now() - new Date(value).getTime();
  const minutes = Math.round(diffMs / 60000);
  if (minutes < 1) return "just now";
  if (minutes < 60) return `${minutes}m ago`;
  const hours = Math.round(minutes / 60);
  if (hours < 24) return `${hours}h ago`;
  return `${Math.round(hours / 24)}d ago`;
}

function LiveBadge({ status }: { status: LiveStatus }) {
  if (status === "live") {
    return (
      <span className="inline-flex items-center gap-1.5 font-mono text-[10px] uppercase tracking-[0.1em] text-success">
        <span className="relative flex size-2">
          <span className="absolute inline-flex size-full animate-ping rounded-full bg-success opacity-60" />
          <span className="relative inline-flex size-2 rounded-full bg-success" />
        </span>
        Live
      </span>
    );
  }

  if (status === "connecting" || status === "reconnecting") {
    return (
      <span className="inline-flex items-center gap-1.5 font-mono text-[10px] uppercase tracking-[0.1em] text-warning">
        <SpinnerGap className="size-3 animate-spin" />
        {status === "connecting" ? "Connecting" : "Reconnecting"}
      </span>
    );
  }

  return (
    <span className="inline-flex items-center gap-1.5 font-mono text-[10px] uppercase tracking-[0.1em] text-muted-foreground">
      <Broadcast weight="bold" className="size-3" />
      Offline
    </span>
  );
}

function ActivityTicker({ items }: { items: ActivityItem[] }) {
  if (items.length === 0) {
    return (
      <p className="font-mono text-[11px] text-muted-foreground">
        Waiting for the next submission...
      </p>
    );
  }

  return (
    <ul className="space-y-1.5" aria-live="polite">
      {items.slice(0, 6).map((item, index) => (
        <li
          key={`${item.at}-${item.nickname}-${index}`}
          className={cn(
            "flex flex-wrap items-baseline gap-x-2 font-mono text-[11px] transition-opacity",
            index === 0 ? "text-foreground" : "text-muted-foreground",
            index > 3 && "opacity-60",
          )}
        >
          <span className="font-medium text-foreground">{item.nickname}</span>
          <span>scored {item.score}</span>
          <span className="text-muted-foreground/70">
            {item.topics.map((topic) => TOPIC_LABEL[topic as Topic] ?? topic).join(" · ")}
          </span>
          {item.mode === "strict" && (
            <span className="rounded-full bg-warning-bg px-1.5 py-0.5 text-[9px] uppercase tracking-[0.06em] text-warning">
              strict
            </span>
          )}
          <span className="ml-auto text-muted-foreground/70">{relativeWhen(item.at)}</span>
        </li>
      ))}
    </ul>
  );
}

export function LeaderboardPage() {
  const token = useSessionStore((state) => state.token);
  const user = useSessionStore((state) => state.user);
  const setLive = useLeaderboardLiveStore((state) => state.setLive);

  const [filter, setFilter] = useState<LeaderboardFilter>({ topic: "all", period: "all", mode: "all" });
  const [data, setData] = useState<LeaderboardResponse | null>(null);
  const [activities, setActivities] = useState<ActivityItem[]>([]);
  const [status, setStatus] = useState<LiveStatus>("connecting");
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [movers, setMovers] = useState<Record<string, "up" | "down">>({});
  const [connectionReady, setConnectionReady] = useState(false);

  const connectionRef = useRef<HubConnection | null>(null);
  const filterRef = useRef(filter);
  const previousRanks = useRef<Map<string, number>>(new Map());
  const moverTimer = useRef<number | null>(null);

  useEffect(() => {
    filterRef.current = filter;
  }, [filter]);

  useEffect(() => {
    setLive(status === "live");
    return () => setLive(false);
  }, [status, setLive]);

  // Trim the ticker so old activity fades away.
  useEffect(() => {
    const timer = window.setInterval(() => {
      setActivities((current) =>
        current.filter((item) => Date.now() - new Date(item.at).getTime() < 5 * 60 * 1000),
      );
    }, 30000);
    return () => window.clearInterval(timer);
  }, []);

  useEffect(() => {
    if (!token) {
      setStatus("offline");
      setConnectionReady(false);
      return;
    }

    const connection = new HubConnectionBuilder()
      .withUrl(`${leaderboardHubUrl()}?sessionToken=${encodeURIComponent(token)}`)
      .withAutomaticReconnect([0, 2000, 5000, 10000])
      .build();

    connectionRef.current = connection;

    connection.on("ReceiveLeaderboardUpdate", (update: LeaderboardUpdate) => {
      const current = filterRef.current;
      if (
        update.topic !== current.topic ||
        update.period !== current.period ||
        update.mode !== current.mode
      ) {
        return; // ignore stale pushes from a filter we already left
      }

      const nextRanks = new Map<string, number>();
      update.entries.forEach((entry, index) => nextRanks.set(entry.nickname, index + 1));

      const changed: Record<string, "up" | "down"> = {};
      nextRanks.forEach((rank, nickname) => {
        const previous = previousRanks.current.get(nickname);
        if (previous !== undefined && previous !== rank) {
          changed[nickname] = rank < previous ? "up" : "down";
        }
      });
      previousRanks.current = nextRanks;

      if (Object.keys(changed).length > 0) {
        setMovers(changed);
        if (moverTimer.current) window.clearTimeout(moverTimer.current);
        moverTimer.current = window.setTimeout(() => setMovers({}), 2000);
      }

      setData({
        topic: update.topic,
        period: update.period,
        mode: update.mode,
        entries: update.entries,
        yourRank: update.yourRank,
      });
    });

    connection.on("ReceiveActivityItem", (item: ActivityItem) => {
      setActivities((current) => [item, ...current].slice(0, 20));
    });

    connection.onreconnecting(() => setStatus("reconnecting"));
    connection.onreconnected(() => {
      setStatus("live");
      void connection.invoke("JoinLeaderboard", filterRef.current).catch(() => undefined);
    });
    connection.onclose(() => {
      setStatus("offline");
      setConnectionReady(false);
    });

    let cancelled = false;
    connection
      .start()
      .then(() => {
        if (cancelled) return;
        setStatus("live");
        setConnectionReady(true);
      })
      .catch(() => {
        if (!cancelled) {
          setStatus("offline");
          setConnectionReady(false);
        }
      });

    return () => {
      cancelled = true;
      setConnectionReady(false);
      connection.off("ReceiveLeaderboardUpdate");
      connection.off("ReceiveActivityItem");
      void connection.stop();
      connectionRef.current = null;
    };
  }, [token]);

  // REST paint + group join whenever the filter changes.
  useEffect(() => {
    if (!token) {
      setData(null);
      setError(null);
      setIsLoading(false);
      return;
    }

    let cancelled = false;
    setIsLoading(true);

    fetchLeaderboard(filter)
      .then((response) => {
        if (cancelled) return;
        previousRanks.current = new Map(
          response.entries.map((entry, index) => [entry.nickname, index + 1]),
        );
        setData(response);
        setError(null);
      })
      .catch((err: unknown) => {
        if (!cancelled) setError(toApiError(err).message);
      })
      .finally(() => {
        if (!cancelled) setIsLoading(false);
      });

    const connection = connectionRef.current;
    if (connectionReady && connection) {
      void connection.invoke("JoinLeaderboard", filter).catch(() => undefined);
    }

    return () => {
      cancelled = true;
    };
  }, [filter, connectionReady, token]);

  useEffect(() => {
    return () => {
      if (moverTimer.current) window.clearTimeout(moverTimer.current);
    };
  }, []);

  const entries = data?.entries ?? [];
  const yourRank = data?.yourRank ?? null;
  const yourNickname = user?.nickname ?? null;
  const isYouInTop = entries.some(
    (entry) => yourNickname && entry.nickname.toLowerCase() === yourNickname.toLowerCase(),
  );

  if (!token) {
    return (
      <AuthRequiredGate
        title="Rank up with a nickname"
        description="Choose a disposable guest nickname or sign in to see the live board, your rank, and how your attempts compare with everyone else."
      />
    );
  }

  return (
    <AppShell>
      <p className="font-mono text-[11px] uppercase tracking-[0.12em] text-muted-foreground">
        Compete · leaderboard
      </p>
      <div className="mt-2 flex flex-wrap items-end justify-between gap-4">
        <h1 className="font-serif text-3xl leading-tight tracking-[-0.02em] text-foreground sm:text-4xl">
          The board moves when you do
        </h1>
        <LiveBadge status={status} />
      </div>
      <section
        aria-label="How the leaderboard is scored"
        className="mt-5 max-w-3xl rounded-xl border border-border bg-card px-4 py-3"
      >
        <div className="flex flex-wrap items-center justify-between gap-2 border-b border-border pb-2">
          <h2 className="font-serif text-base text-foreground">How the board is scored</h2>
          <span className="font-mono text-[10px] uppercase tracking-[0.08em] text-muted-foreground">
            Live ranking
          </span>
        </div>
        <dl className="mt-3 grid gap-3 text-xs leading-relaxed text-muted-foreground sm:grid-cols-3">
          <div>
            <dt className="font-medium text-foreground">Weighted points</dt>
            <dd className="mt-1 tabular-nums">MCQ 10 / 20 / 30<br />Coding 20 / 40 / 60</dd>
          </div>
          <div>
            <dt className="font-medium text-foreground">Coding credit</dt>
            <dd className="mt-1">Points scale with passed test cases.</dd>
          </div>
          <div>
            <dt className="font-medium text-foreground">Tie-breaker</dt>
            <dd className="mt-1">Higher average accuracy, then earlier submission.</dd>
          </div>
        </dl>
        <p className="mt-3 border-t border-border pt-2 text-[11px] leading-relaxed text-muted-foreground">
          Easy / medium / hard. Flagged strict-mode attempts are excluded from ranking.
        </p>
      </section>

      <div className="mt-8 flex flex-wrap items-center gap-3 border-y border-border py-3">
        <label className="flex items-center gap-2">
          <span className="font-mono text-[10px] uppercase tracking-[0.1em] text-muted-foreground">
            Topic
          </span>
          <select
            value={filter.topic}
            onChange={(event) => setFilter((current) => ({ ...current, topic: event.target.value }))}
            className="h-8 rounded-md border border-border bg-card px-2 text-xs text-foreground outline-none focus-visible:ring-2 focus-visible:ring-ring/40"
          >
            <option value="all">All topics</option>
            {ALL_TOPICS.map((topic) => (
              <option key={topic} value={topic}>
                {TOPIC_LABEL[topic]}
              </option>
            ))}
          </select>
        </label>

        <div className="flex items-center gap-1 rounded-md border border-border bg-card p-0.5">
          {PERIODS.map((period) => (
            <button
              key={period.value}
              type="button"
              onClick={() => setFilter((current) => ({ ...current, period: period.value }))}
              className={cn(
                "rounded px-2.5 py-1 font-mono text-[10px] uppercase tracking-[0.08em] transition-colors",
                filter.period === period.value
                  ? "bg-foreground text-background"
                  : "text-muted-foreground hover:text-foreground",
              )}
            >
              {period.label}
            </button>
          ))}
        </div>

        <label className="flex items-center gap-2">
          <span className="font-mono text-[10px] uppercase tracking-[0.1em] text-muted-foreground">
            Mode
          </span>
          <select
            value={filter.mode}
            onChange={(event) =>
              setFilter((current) => ({ ...current, mode: event.target.value as LeaderboardMode }))
            }
            className="h-8 rounded-md border border-border bg-card px-2 text-xs text-foreground outline-none focus-visible:ring-2 focus-visible:ring-ring/40"
          >
            {MODES.map((mode) => (
              <option key={mode.value} value={mode.value}>
                {mode.label}
              </option>
            ))}
          </select>
        </label>

        <span className="ml-auto font-mono text-[10px] uppercase tracking-[0.08em] text-muted-foreground">
          Top 100 · your rank updates live
        </span>
      </div>

      {error ? (
        <div className="mt-10 rounded-xl border border-danger/25 bg-danger-bg px-6 py-10 text-center">
          <WarningCircle weight="bold" className="mx-auto size-8 text-danger" />
          <p className="mt-3 text-sm text-danger">{error}</p>
          <Button variant="outline" className="mt-5" onClick={() => window.location.reload()}>
            Retry
          </Button>
        </div>
      ) : isLoading && !data ? (
        <div className="mt-10 flex justify-center py-16">
          <SpinnerGap className="size-7 animate-spin text-muted-foreground" />
        </div>
      ) : (
        <>
          {yourRank && !isYouInTop && (
            <div className="mt-6 flex flex-wrap items-center justify-between gap-3 rounded-xl border border-warning/30 bg-warning-bg px-4 py-3">
              <p className="font-mono text-[11px] uppercase tracking-[0.1em] text-warning">
                You are just outside the top 100
              </p>
              <p className="font-mono text-sm text-warning">
                Rank #{yourRank.rank} · {yourRank.score} pts · {yourRank.averageAccuracyPercent.toFixed(0)}% avg
              </p>
            </div>
          )}

          <div className="mt-4 overflow-x-auto rounded-xl border border-border bg-card">
            <table className="w-full border-collapse text-left">
              <thead>
                <tr className="border-b border-border bg-muted/30">
                  {["Rank", "Student", "Score", "Avg", "Attempts", "Last activity"].map((heading) => (
                    <th
                      key={heading}
                      className="px-4 py-2.5 font-mono text-[10px] uppercase tracking-[0.1em] text-muted-foreground"
                    >
                      {heading}
                    </th>
                  ))}
                </tr>
              </thead>
              <tbody aria-live="polite">
                {entries.length === 0 && (
                  <tr>
                    <td colSpan={6} className="px-4 py-14 text-center">
                      <Trophy weight="bold" className="mx-auto size-7 text-muted-foreground" />
                      <p className="mt-3 text-sm text-muted-foreground">
                        Nobody has submitted an attempt for this filter yet.
                      </p>
                      <Button asChild size="sm" className="mt-4">
                        <Link to="/tests/new">Be the first</Link>
                      </Button>
                    </td>
                  </tr>
                )}
                {entries.map((entry, index) => {
                  const isYou =
                    yourNickname !== null &&
                    entry.nickname.toLowerCase() === yourNickname.toLowerCase();
                  const mover = movers[entry.nickname];

                  return (
                    <tr
                      key={entry.nickname}
                      className={cn(
                        "border-b border-border/70 transition-colors last:border-b-0",
                        isYou ? "bg-warning-bg/70" : "hover:bg-muted/20",
                        mover === "up" && "bg-success-bg/60",
                        mover === "down" && "bg-danger-bg/50",
                      )}
                    >
                      <td className="px-4 py-3">
                        <span className="inline-flex items-center gap-1 font-mono text-sm text-foreground">
                          {index + 1}
                          {mover === "up" && <ArrowUp weight="bold" className="size-3 text-success" />}
                          {mover === "down" && (
                            <ArrowDown weight="bold" className="size-3 text-danger" />
                          )}
                        </span>
                      </td>
                      <td className="px-4 py-3">
                        <span className="inline-flex items-center gap-2 text-sm text-foreground">
                          {entry.nickname}
                          {isYou && (
                            <span className="rounded-full bg-warning/15 px-1.5 py-0.5 font-mono text-[9px] uppercase tracking-[0.06em] text-warning">
                              you
                            </span>
                          )}
                        </span>
                      </td>
                      <td className="px-4 py-3 font-mono text-sm font-medium text-foreground">
                        {entry.score}
                        {index < 3 && (
                          <span className="ml-2 rounded-full bg-warning/15 px-1.5 py-0.5 text-[9px] uppercase tracking-[0.06em] text-warning">
                            top {index + 1}
                          </span>
                        )}
                      </td>
                      <td className="px-4 py-3 font-mono text-xs text-muted-foreground">
                        {entry.averageAccuracyPercent.toFixed(0)}%
                      </td>
                      <td className="px-4 py-3 font-mono text-xs text-muted-foreground">
                        {entry.attemptCount}
                      </td>
                      <td className="px-4 py-3 font-mono text-xs text-muted-foreground">
                        {formatWhen(entry.lastAttemptAt)}
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>

          <section className="mt-8 rounded-xl border border-border bg-card p-5">
            <div className="flex items-center justify-between">
              <h2 className="font-serif text-lg text-foreground">Live activity</h2>
              <span className="font-mono text-[10px] uppercase tracking-[0.08em] text-muted-foreground">
                {activities.length} recent
              </span>
            </div>
            <div className="mt-3">
              <ActivityTicker items={activities} />
            </div>
          </section>
        </>
      )}
    </AppShell>
  );
}
