export type UserRole = "Student" | "Admin";
export type CategoryType = "Product" | "Academic" | "Service";
export type ProductStatus = "Draft" | "Active" | "Paused" | "OutOfStock" | "Deleted";
export type PaymentMethod = "Yape" | "Plin" | "Cash" | "Card";
export type OrderStatus = "PendingAppointment" | "Confirmed" | "Delivered" | "Cancelled";
export type AppointmentStatus = "Pending" | "Confirmed" | "Completed" | "NoShow";

export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  instance?: string;
  errors?: Record<string, string[]>;
}

export interface PagedResponse<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface CampusResponse {
  id: string;
  universityId: string;
  name: string;
  address: string;
}

export interface MeetingPointResponse {
  id: string;
  campusId: string;
  code: string;
  name: string;
  reference: string;
}

export interface CategoryResponse {
  id: string;
  name: string;
  slug: string;
  type: CategoryType;
}

export interface ProductImageResponse {
  id: string;
  r2ObjectKey: string;
  publicUrl: string;
  isPrimary: boolean;
  sortOrder: number;
}

export interface ProductListItemResponse {
  id: string;
  title: string;
  price: number;
  stock: number;
  status: ProductStatus;
  categoryId: string;
  categoryName: string;
  campusId: string;
  campusName: string;
  sellerId: string;
  sellerName: string;
  sellerReputation: number;
  primaryImageUrl?: string | null;
  createdAt: string;
}

export interface ProductDetailResponse {
  id: string;
  universityId: string;
  title: string;
  description: string;
  price: number;
  stock: number;
  status: ProductStatus;
  categoryId: string;
  categoryName: string;
  campusId: string;
  campusName: string;
  sellerId: string;
  sellerName: string;
  sellerReputation: number;
  version: number;
  createdAt: string;
  images: ProductImageResponse[];
}

export interface CurrentUserResponse {
  userId: string;
  universityId: string;
  institutionalEmail: string;
  emailVerified: boolean;
  role: UserRole;
  studentCode: string;
  fullName: string;
  career: string;
  defaultCampusId: string;
  reputationScore: number;
  missedAppointments: number;
  blockedUntil?: string | null;
}

export interface AuthSessionResponse {
  accessToken: string;
  expiresAt: string;
  user: CurrentUserResponse;
}

export interface CartItemResponse {
  productId: string;
  title: string;
  quantity: number;
  currentPrice: number;
  currentStock: number;
  status: ProductStatus;
  isAvailable: boolean;
  primaryImageUrl?: string | null;
}

export interface CartSellerGroupResponse {
  sellerId: string;
  sellerName: string;
  campusId: string;
  campusName: string;
  subtotal: number;
  items: CartItemResponse[];
}

export interface CartResponse {
  cartId?: string | null;
  totalItems: number;
  groups: CartSellerGroupResponse[];
}

export interface SellerAvailabilityResponse {
  id: string;
  sellerId: string;
  campusId: string;
  campusName: string;
  dayOfWeek: number;
  startTime: string;
  endTime: string;
  isActive: boolean;
}

export interface OrderItemResponse {
  productId: string;
  productTitle: string;
  quantity: number;
  unitPrice: number;
}

export interface AppointmentSummaryResponse {
  appointmentId: string;
  meetingPointId: string;
  meetingPointName: string;
  meetingPointReference: string;
  startsAt: string;
  endsAt: string;
  status: AppointmentStatus;
  failedAttempts: number;
  version: number;
  otpCode?: string | null;
}

export interface OrderSummaryResponse {
  id: string;
  campusId: string;
  campusName: string;
  buyerId: string;
  buyerName: string;
  sellerId: string;
  sellerName: string;
  total: number;
  paymentMethod: PaymentMethod;
  status: OrderStatus;
  createdAt: string;
  appointmentStartsAt: string;
  appointmentStatus: AppointmentStatus;
}

export interface OrderDetailResponse {
  id: string;
  universityId: string;
  campusId: string;
  campusName: string;
  buyerId: string;
  buyerName: string;
  sellerId: string;
  sellerName: string;
  total: number;
  paymentMethod: PaymentMethod;
  status: OrderStatus;
  createdAt: string;
  items: OrderItemResponse[];
  appointment: AppointmentSummaryResponse;
}

export interface AppointmentResponse {
  id: string;
  orderId: string;
  meetingPointId: string;
  startsAt: string;
  endsAt: string;
  status: AppointmentStatus;
  failedAttempts: number;
  version: number;
}

export interface PresignedUploadResponse {
  uploadUrl: string;
  r2ObjectKey: string;
  publicUrl: string;
  expiresAt: string;
}
