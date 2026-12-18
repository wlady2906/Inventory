import { environment } from "../environments/environment";

export const API_URL = environment.apiUrl;

export const ENDPOINTS = {
  login: `${API_URL}/auth/login`,
  products: `${API_URL}/products`,
  suppliers: `${API_URL}/suppliers`,
};
