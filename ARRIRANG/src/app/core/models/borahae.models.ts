export interface Product {
  id: number;
  name: string;
  category: string;
  description: string;
  price: number;
  stock: number;
  status: 'In stock' | 'Low stock' | 'Sold out';
  imageUrl?: string;
}

export interface Transaction {
  id: number;
  number: string;
  buyer: string;
  product: string;
  quantity: number;
  total: number;
  date: string;
  status: 'Paid' | 'Pending' | 'Cancelled';
  productId?: number;
  subtotal?: number;
  ppn?: number;
  items?: { id: number; productId: number; product: string; quantity: number; unitPrice: number; subtotal: number }[];
}

export interface ArmyTodo {
  id: number;
  title: string;
  category: string;
  done: boolean;
  description?: string;
  dueDate?: string | null;
}

export interface StayListing {
  id: number;
  name: string;
  city: string;
  area: string;
  checkIn: string;
  checkOut: string;
  capacity: number;
  price: number;
  description: string;
  contact: string;
  available: boolean;
}

export interface DemoNewsItem {
  id: number;
  category: string;
  title: string;
  summary: string;
  publishedAt: string;
}

export interface DemoEvent {
  id: number;
  title: string;
  category: string;
  city: string;
  date: string;
}

export interface AdminMenu {
  id: number;
  label: string;
  route: string;
  parentId: number | null;
  icon: string;
  sortOrder?: number;
  permissionKey?: string | null;
}

export interface UserSummary {
  id: string;
  name: string;
  email: string;
  role: string;
  status: string;
}

export interface RolePermissions {
  id: string;
  name: string;
  permissions: string[];
  dashboard: boolean;
  products: boolean;
  sales: boolean;
  users: boolean;
  menus: boolean;
  privileges: boolean;
}

export interface DashboardSummary {
  totalProducts: number;
  totalSales: number;
  totalTransactions: number;
  totalUsers: number;
  totalTodos: number;
  totalStock: number;
}

export interface DashboardProduct {
  id: number;
  name: string;
  category: string;
  sold: number;
  stock: number;
}

export interface MonthlySales {
  year: number;
  month: number;
  total: number;
  transactions: number;
}

export interface BtsMember {
  id: number;
  name: string;
  stageName: string;
  position: string | null;
  description: string;
  imageUrl: string | null;
}

export interface AlbumTrack {
  id: number;
  trackNumber: number;
  title: string;
  duration: string | null;
}

export interface Album {
  id: number;
  title: string;
  description: string;
  releaseDate: string | null;
  coverImageUrl: string | null;
  tracks: AlbumTrack[];
}
