export type ResourceFormat = "markdown" | "link";

export type ResourceTopic =
  | "dsa"
  | "dbms"
  | "os"
  | "cn"
  | "aptitude"
  | "system-design"
  | "hr";

export type ResourceSummary = {
  id: number;
  title: string;
  topic: ResourceTopic | string;
  format: ResourceFormat;
  url?: string | null;
  createdById: number;
  authorNickname: string;
  upvoteCount: number;
  myVote: number | null;
  isBookmarked: boolean;
  myPercentRead: number | null;
  createdAt: string;
};

export type ResourceDetail = {
  id: number;
  title: string;
  topic: ResourceTopic | string;
  format: ResourceFormat;
  content?: string | null;
  url?: string | null;
  createdById: number;
  authorNickname: string;
  upvoteCount: number;
  myVote: number | null;
  isBookmarked: boolean;
  myPercentRead: number | null;
  createdAt: string;
  updatedAt: string;
};

export type CreateResourceInput = {
  title: string;
  topic: ResourceTopic | string;
  format: ResourceFormat;
  content?: string | null;
  url?: string | null;
};

export type VoteResult = {
  upvoteCount: number;
  myVote: number | null;
};

export type PaginationMeta = {
  total: number;
  page: number;
  pageSize: number;
};

export type ResourceFilterParams = {
  topic?: ResourceTopic | string;
  format?: ResourceFormat | string;
  q?: string;
  sort?: "upvotes" | "newest" | string;
  page?: number;
  pageSize?: number;
};

export type ApiResponse<T> = {
  data: T;
  meta?: PaginationMeta | null;
};

export type ResourcesResponse = {
  data: ResourceSummary[];
  meta: PaginationMeta;
};
