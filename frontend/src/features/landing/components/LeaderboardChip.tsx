import { cn } from "@/shared/lib/utils";

type LeaderboardRow = {
  rank: string;
  name: string;
  points: string;
  you?: boolean;
};

const ROWS: LeaderboardRow[] = [
  { rank: "1", name: "you", points: "842", you: true },
  { rank: "2", name: "nightowl", points: "796" },
  { rank: "3", name: "kebab_case", points: "754" },
];

export function LeaderboardChip() {
  return (
    <div className="absolute -bottom-5 -left-[26px] z-[3] min-w-[224px] rounded-xl border border-border bg-card px-[18px] py-[13px] max-[940px]:bottom-[-14px] max-[940px]:left-0 max-[640px]:static max-[640px]:mt-3.5 max-[640px]:w-full max-[640px]:min-w-0">
      <div className="mb-[9px] flex items-center gap-2 font-mono text-[10.5px] font-medium uppercase tracking-[0.08em] text-muted-foreground">
        <span className="size-[7px] rounded-full bg-success" />
        Live leaderboard
      </div>
      {ROWS.map((row) => (
        <div
          key={row.rank}
          className={cn(
            "flex items-center justify-between py-[3px] font-mono text-xs",
            row.you ? "font-semibold text-foreground" : "text-muted-foreground",
          )}
        >
          <span>
            <span className="mr-2 text-[11px] text-muted-foreground">
              {row.rank}
            </span>
            {row.name}
          </span>
          <span className={row.you ? "font-semibold" : "font-medium"}>
            {row.points}
          </span>
        </div>
      ))}
    </div>
  );
}
