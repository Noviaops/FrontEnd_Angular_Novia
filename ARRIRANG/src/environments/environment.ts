export type MenuSource = 'demo' | 'api';
export type DataSource = 'demo' | 'api';

export const environment: {
  dataSource: DataSource;
  apiBaseUrl: string;
  menuSource: MenuSource;
  menuApiUrl: string;
} = {
  dataSource: 'api',
  apiBaseUrl: '/api',
  menuSource: 'api',
  menuApiUrl: '/api/menus',
};
