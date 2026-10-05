import { Check, Flame } from "@phosphor-icons/react";
import { LeaderboardChip } from "@/features/landing/components/LeaderboardChip";

const TEST_PILLS = ["sample · passed", "hidden 01 · passed", "hidden 02 · passed"];

export function PreviewWindow() {
  return (
    <div className="relative">
      <div className="absolute -top-3.5 -right-4 z-[3] inline-flex items-center gap-[7px] rounded-full border border-border bg-card px-3.5 py-1.5 font-mono text-[11.5px] text-foreground max-[940px]:right-0 max-[640px]:-top-3 max-[640px]:right-2">
        <Flame weight="bold" className="size-3.5 text-warning" />
        <b className="font-semibold">12</b>
        <span className="text-[10.5px] uppercase tracking-[0.04em] text-muted-foreground">
          day streak
        </span>
      </div>
      <div className="overflow-hidden rounded-xl border border-border bg-card">
        <div className="flex items-center gap-1.5 border-b border-border bg-background px-4 py-[11px]">
          <span className="size-2.5 rounded-full bg-dot" />
          <span className="size-2.5 rounded-full bg-dot" />
          <span className="size-2.5 rounded-full bg-dot" />
          <span className="ml-1.5 font-mono text-xs font-medium text-foreground">
            two-sum.js
          </span>
          <span className="ml-auto font-mono text-[10.5px] uppercase tracking-[0.06em] text-muted-foreground">
            javascript
          </span>
        </div>
        <pre className="overflow-x-auto bg-card px-[22px] py-5 font-mono text-[13px] leading-[1.75] text-foreground">
          <span className="text-muted-foreground">
            {"/"}
            {"/"} 3 of 3 test cases passing
          </span>
          {"\n"}
          <span className="text-info">function</span>{" "}
          <span className="font-medium text-info">twoSum</span>
          {"(nums, target) {\n  "}
          <span className="text-info">const</span>
          {" seen = "}
          <span className="text-info">new</span>{" "}
          <span className="font-medium text-info">Map</span>
          {"();\n  "}
          <span className="text-info">for</span>
          {" ("}
          <span className="text-info">let</span>
          {" i = "}
          <span className="text-warning">0</span>
          {"; i < nums.length; i++) {\n    "}
          <span className="text-info">const</span>
          {" need = target - nums[i];\n    "}
          <span className="text-info">if</span>
          {" (seen.has(need))\n      "}
          <span className="text-info">return</span>
          {" [seen.get(need), i];\n    seen."}
          <span className="font-medium text-info">set</span>
          {"(nums[i], i);\n  }\n}"}
        </pre>
        <div className="flex flex-wrap items-center gap-2 border-t border-border bg-background px-[18px] py-3">
          {TEST_PILLS.map((pill) => (
            <span
              key={pill}
              className="inline-flex items-center gap-1.5 rounded-[6px] border border-green-line bg-success-bg px-2.5 py-1 font-mono text-[11px] font-medium text-success"
            >
              <Check weight="bold" className="size-[13px]" />
              {pill}
            </span>
          ))}
          <span className="ml-auto font-mono text-[11px] text-muted-foreground">
            12ms · 100% pass
          </span>
        </div>
      </div>
      <LeaderboardChip />
    </div>
  );
}
