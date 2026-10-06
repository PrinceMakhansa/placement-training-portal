import { ALL_TOPICS, TOPIC_LABEL } from "@/shared/lib/topics";
import { Input } from "@/shared/ui/input";
import { Button } from "@/shared/ui/button";
import { MagnifyingGlass, X } from "@phosphor-icons/react";
import type { QuestionDifficulty, QuestionType } from "../types";

type QuestionFiltersProps = {
  selectedTopic: string | undefined;
  onSelectTopic: (topic: string | undefined) => void;
  selectedDifficulty: QuestionDifficulty | undefined;
  onSelectDifficulty: (difficulty: QuestionDifficulty | undefined) => void;
  selectedType: QuestionType | undefined;
  onSelectType: (type: QuestionType | undefined) => void;
  searchQuery: string;
  onSearchChange: (query: string) => void;
  onClearFilters: () => void;
};

const DIFFICULTIES: QuestionDifficulty[] = ["easy", "medium", "hard"];
const TYPES: { value: QuestionType; label: string }[] = [
  { value: "mcq", label: "MCQ" },
  { value: "coding", label: "Coding" },
  { value: "interview-prompt", label: "Interview" },
];

export function QuestionFilters({
  selectedTopic,
  onSelectTopic,
  selectedDifficulty,
  onSelectDifficulty,
  selectedType,
  onSelectType,
  searchQuery,
  onSearchChange,
  onClearFilters,
}: QuestionFiltersProps) {
  const hasActiveFilters =
    Boolean(selectedTopic) ||
    Boolean(selectedDifficulty) ||
    Boolean(selectedType) ||
    Boolean(searchQuery);

  return (
    <div className="space-y-4 rounded-xl border border-border bg-card/60 p-4 shadow-sm">
      <div className="relative">
        <MagnifyingGlass
          weight="bold"
          className="absolute left-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground"
        />
        <Input
          type="text"
          placeholder="Search by title or description..."
          value={searchQuery}
          onChange={(e) => onSearchChange(e.target.value)}
          className="pl-9 bg-background"
        />
      </div>

      <div className="flex flex-wrap items-center gap-2">
        <span className="font-mono text-xs uppercase tracking-wider text-muted-foreground mr-1">
          Topic:
        </span>
        <Button
          type="button"
          size="sm"
          variant={!selectedTopic ? "default" : "outline"}
          onClick={() => onSelectTopic(undefined)}
          className="h-7 text-xs rounded-full"
        >
          All
        </Button>
        {ALL_TOPICS.map((topic) => (
          <Button
            key={topic}
            type="button"
            size="sm"
            variant={selectedTopic === topic ? "default" : "outline"}
            onClick={() =>
              onSelectTopic(selectedTopic === topic ? undefined : topic)
            }
            className="h-7 text-xs rounded-full"
          >
            {TOPIC_LABEL[topic]}
          </Button>
        ))}
      </div>

      <div className="flex flex-wrap items-center justify-between gap-4 pt-1">
        <div className="flex flex-wrap items-center gap-2">
          <span className="font-mono text-xs uppercase tracking-wider text-muted-foreground mr-1">
            Difficulty:
          </span>
          {DIFFICULTIES.map((diff) => (
            <Button
              key={diff}
              type="button"
              size="sm"
              variant={selectedDifficulty === diff ? "default" : "outline"}
              onClick={() =>
                onSelectDifficulty(selectedDifficulty === diff ? undefined : diff)
              }
              className="h-7 text-xs capitalize"
            >
              {diff}
            </Button>
          ))}
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <span className="font-mono text-xs uppercase tracking-wider text-muted-foreground mr-1">
            Type:
          </span>
          {TYPES.map((t) => (
            <Button
              key={t.value}
              type="button"
              size="sm"
              variant={selectedType === t.value ? "default" : "outline"}
              onClick={() =>
                onSelectType(selectedType === t.value ? undefined : t.value)
              }
              className="h-7 text-xs"
            >
              {t.label}
            </Button>
          ))}
        </div>

        {hasActiveFilters && (
          <Button
            type="button"
            variant="ghost"
            size="sm"
            onClick={onClearFilters}
            className="h-7 text-xs text-muted-foreground hover:text-foreground ml-auto"
          >
            <X weight="bold" className="mr-1 size-3.5" />
            Reset filters
          </Button>
        )}
      </div>
    </div>
  );
}
