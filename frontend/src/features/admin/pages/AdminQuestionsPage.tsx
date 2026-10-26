import { useEffect, useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { AppShell } from "@/shared/layout/AppShell";
import { Button } from "@/shared/ui/button";
import { Input } from "@/shared/ui/input";
import {
  Dialog,
  DialogContent,
  DialogHeader,
  DialogTitle,
} from "@/shared/ui/dialog";
import { useAdminStore } from "../stores/useAdminStore";
import {
  fetchAdminQuestions,
  createAdminQuestion,
  updateAdminQuestion,
  deleteAdminQuestion,
} from "../api";
import type { AdminQuestion, CreateQuestionPayload } from "../types";
import { QuestionTable } from "../components/QuestionTable";
import { QuestionForm } from "../components/QuestionForm";
import { BulkImportDialog } from "../components/BulkImportDialog";
import { ALL_TOPICS, TOPIC_LABEL } from "@/shared/lib/topics";
import {
  Plus,
  UploadSimple,
  SignOut,
  SpinnerGap,
  CaretLeft,
  CaretRight,
  MagnifyingGlass,
  Flag,
} from "@phosphor-icons/react";
import { fetchAdminReports } from "@/features/reports/api";

export function AdminQuestionsPage() {
  const navigate = useNavigate();
  const isAuthenticated = useAdminStore((state) => state.isAuthenticated);
  const logout = useAdminStore((state) => state.logout);

  const [questions, setQuestions] = useState<AdminQuestion[]>([]);
  const [total, setTotal] = useState(0);
  const [page, setPage] = useState(1);
  const pageSize = 15;

  const [topic, setTopic] = useState<string>("");
  const [type, setType] = useState<string>("");
  const [status, setStatus] = useState<string>("");
  const [search, setSearch] = useState("");
  const [debouncedSearch, setDebouncedSearch] = useState("");

  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  // Modal states
  const [isFormOpen, setIsFormOpen] = useState(false);
  const [editingQuestion, setEditingQuestion] = useState<AdminQuestion | null>(null);
  const [isSubmittingForm, setIsSubmittingForm] = useState(false);
  const [isBulkImportOpen, setIsBulkImportOpen] = useState(false);

  useEffect(() => {
    if (!isAuthenticated) {
      navigate("/admin/login", { replace: true });
    }
  }, [isAuthenticated, navigate]);

  useEffect(() => {
    const timer = setTimeout(() => {
      setDebouncedSearch(search);
      setPage(1);
    }, 300);
    return () => clearTimeout(timer);
  }, [search]);

  const [refreshKey, setRefreshKey] = useState(0);
  const [openReports, setOpenReports] = useState<number | null>(null);

  useEffect(() => {
    if (!isAuthenticated) return;

    let cancelled = false;
    fetchAdminReports({ status: "open", page: 1, pageSize: 1 })
      .then((response) => {
        if (!cancelled) setOpenReports(response.meta.total);
      })
      .catch(() => {
        if (!cancelled) setOpenReports(null);
      });

    return () => {
      cancelled = true;
    };
  }, [isAuthenticated, refreshKey]);

  useEffect(() => {
    if (!isAuthenticated) return;

    let isCancelled = false;

    async function loadData() {
      try {
        const res = await fetchAdminQuestions({
          topic: topic || undefined,
          type: type || undefined,
          status: status || undefined,
          q: debouncedSearch.trim() || undefined,
          page,
          pageSize,
        });

        if (!isCancelled) {
          setQuestions(res.data);
          setTotal(res.meta.total);
          setError(null);
        }
      } catch (err: unknown) {
        if (!isCancelled) {
          setError(
            err instanceof Error ? err.message : "Failed to load admin questions."
          );
        }
      } finally {
        if (!isCancelled) {
          setIsLoading(false);
        }
      }
    }

    void loadData();

    return () => {
      isCancelled = true;
    };
  }, [isAuthenticated, topic, type, status, debouncedSearch, page, refreshKey]);

  function reloadQuestions() {
    setRefreshKey((k) => k + 1);
  }

  async function handleFormSubmit(payload: CreateQuestionPayload) {
    setIsSubmittingForm(true);
    try {
      if (editingQuestion) {
        await updateAdminQuestion(editingQuestion.id, payload);
      } else {
        await createAdminQuestion(payload);
      }
      setIsFormOpen(false);
      setEditingQuestion(null);
      await reloadQuestions();
    } finally {
      setIsSubmittingForm(false);
    }
  }

  async function handleDelete(id: number) {
    await deleteAdminQuestion(id);
    await reloadQuestions();
  }

  function handleOpenCreate() {
    setEditingQuestion(null);
    setIsFormOpen(true);
  }

  function handleOpenEdit(q: AdminQuestion) {
    setEditingQuestion(q);
    setIsFormOpen(true);
  }

  const totalPages = Math.max(1, Math.ceil(total / pageSize));

  return (
    <AppShell className="max-w-[1120px] py-10 space-y-8">
      {/* Top Header */}
      <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <p className="font-mono text-xs uppercase tracking-widest text-muted-foreground">
            Admin Panel
          </p>
          <h1 className="font-serif text-3xl font-normal text-foreground">
            Question Bank Manager
          </h1>
          <p className="text-sm text-muted-foreground">
            Manage practice questions, sample test cases, and rubrics.
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <Button variant="outline" size="sm" asChild>
            <Link to="/admin/reports" className="gap-1.5">
              <Flag weight="bold" className="size-4" />
              Reports
              {openReports !== null && openReports > 0 && (
                <span className="rounded-full bg-danger-bg px-1.5 py-0.5 font-mono text-[10px] text-danger">
                  {openReports}
                </span>
              )}
            </Link>
          </Button>
          <Button
            variant="outline"
            size="sm"
            onClick={() => setIsBulkImportOpen(true)}
          >
            <UploadSimple weight="bold" className="mr-1.5 size-4" />
            Bulk Import
          </Button>
          <Button size="sm" onClick={handleOpenCreate}>
            <Plus weight="bold" className="mr-1.5 size-4" />
            Add Question
          </Button>
          <Button
            variant="ghost"
            size="sm"
            onClick={logout}
            className="text-muted-foreground hover:text-foreground"
          >
            <SignOut weight="bold" className="mr-1 size-4" />
            Sign Out
          </Button>
        </div>
      </div>

      {/* Filter / Search Bar */}
      <div className="grid grid-cols-1 gap-3 rounded-xl border border-border bg-card p-4 sm:grid-cols-4">
        <div className="relative sm:col-span-1">
          <MagnifyingGlass
            weight="bold"
            className="absolute left-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground"
          />
          <Input
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            placeholder="Search questions..."
            className="pl-9 bg-background"
          />
        </div>

        <div>
          <select
            value={topic}
            onChange={(e) => {
              setTopic(e.target.value);
              setPage(1);
            }}
            className="w-full rounded-md border border-border bg-background px-3 py-2 text-xs focus:outline-none focus:ring-1 focus:ring-primary"
          >
            <option value="">All Topics</option>
            {ALL_TOPICS.map((t) => (
              <option key={t} value={t}>
                {TOPIC_LABEL[t]}
              </option>
            ))}
          </select>
        </div>

        <div>
          <select
            value={type}
            onChange={(e) => {
              setType(e.target.value);
              setPage(1);
            }}
            className="w-full rounded-md border border-border bg-background px-3 py-2 text-xs focus:outline-none focus:ring-1 focus:ring-primary"
          >
            <option value="">All Types</option>
            <option value="mcq">MCQ</option>
            <option value="coding">Coding</option>
            <option value="interview-prompt">Interview</option>
          </select>
        </div>

        <div>
          <select
            value={status}
            onChange={(e) => {
              setStatus(e.target.value);
              setPage(1);
            }}
            className="w-full rounded-md border border-border bg-background px-3 py-2 text-xs focus:outline-none focus:ring-1 focus:ring-primary"
          >
            <option value="">All Statuses</option>
            <option value="approved">Approved</option>
            <option value="pending">Pending</option>
            <option value="rejected">Rejected</option>
          </select>
        </div>
      </div>

      {/* Table Content */}
      {isLoading ? (
        <div className="flex flex-col items-center justify-center py-20 text-muted-foreground space-y-3">
          <SpinnerGap weight="bold" className="size-8 animate-spin text-primary" />
          <p className="text-sm">Loading questions...</p>
        </div>
      ) : error ? (
        <div className="rounded-xl border border-destructive/20 bg-destructive/10 p-6 text-center text-sm text-destructive">
          <p className="font-medium">Error loading admin questions</p>
          <p className="mt-1 text-xs">{error}</p>
          <Button
            variant="outline"
            size="sm"
            onClick={reloadQuestions}
            className="mt-4"
          >
            Retry
          </Button>
        </div>
      ) : questions.length === 0 ? (
        <div className="rounded-xl border border-dashed border-border py-16 text-center space-y-3">
          <p className="font-serif text-lg text-foreground">No questions found</p>
          <p className="text-sm text-muted-foreground">
            No questions match your filter query.
          </p>
          <Button size="sm" onClick={handleOpenCreate}>
            Add First Question
          </Button>
        </div>
      ) : (
        <QuestionTable
          questions={questions}
          onEdit={handleOpenEdit}
          onDelete={handleDelete}
        />
      )}

      {/* Pagination */}
      {totalPages > 1 && (
        <div className="flex items-center justify-center gap-3 pt-4">
          <Button
            variant="outline"
            size="sm"
            disabled={page <= 1}
            onClick={() => setPage((p) => Math.max(1, p - 1))}
          >
            <CaretLeft weight="bold" className="mr-1 size-3.5" />
            Previous
          </Button>
          <span className="font-mono text-xs text-muted-foreground">
            Page {page} of {totalPages} ({total} items)
          </span>
          <Button
            variant="outline"
            size="sm"
            disabled={page >= totalPages}
            onClick={() => setPage((p) => Math.min(totalPages, p + 1))}
          >
            Next
            <CaretRight weight="bold" className="ml-1 size-3.5" />
          </Button>
        </div>
      )}

      {/* Create / Edit Dialog */}
      <Dialog
        open={isFormOpen}
        onOpenChange={(open) => {
          if (!open) {
            setIsFormOpen(false);
            setEditingQuestion(null);
          }
        }}
      >
        <DialogContent className="max-w-2xl max-h-[90vh] overflow-y-auto">
          <DialogHeader>
            <DialogTitle className="font-serif text-2xl font-normal">
              {editingQuestion ? "Edit Question" : "Create New Question"}
            </DialogTitle>
          </DialogHeader>

          <QuestionForm
            initialData={editingQuestion}
            onSubmit={handleFormSubmit}
            onCancel={() => {
              setIsFormOpen(false);
              setEditingQuestion(null);
            }}
            isSubmitting={isSubmittingForm}
          />
        </DialogContent>
      </Dialog>

      {/* Bulk Import Dialog */}
      <BulkImportDialog
        isOpen={isBulkImportOpen}
        onClose={() => setIsBulkImportOpen(false)}
        onSuccess={reloadQuestions}
      />
    </AppShell>
  );
}
