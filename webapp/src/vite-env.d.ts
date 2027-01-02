/// <reference types="vite/client" />

interface ImportMetaEnv {
  /** Tag de la versión. La define scripts/armar-version.sh; en desarrollo no está. */
  readonly VITE_APP_VERSION?: string;
}
