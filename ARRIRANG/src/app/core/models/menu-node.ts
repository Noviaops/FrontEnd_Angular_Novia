export interface MenuNode {
  id: number | string;
  label?: string;
  name?: string;
  title?: string;
  icon?: string;
  iconClass?: string;
  route?: string;
  url?: string;
  path?: string;
  menuId?: number | string;
  parentId?: number | null;
  sortOrder?: number;
  permissionKey?: string | null;
  children?: MenuNode[];
  subMenus?: MenuNode[];
  childMenus?: MenuNode[];
}
