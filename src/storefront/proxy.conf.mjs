// Dev-server proxy: forwards /api to the Zrnko gateway.
// Target: GATEWAY_URL → Aspire service discovery (services__gateway__http__0 / https) → local default.
const target =
  process.env.GATEWAY_URL ||
  process.env.services__gateway__http__0 ||
  process.env.services__gateway__https__0 ||
  'http://localhost:5100';

console.log(`[proxy] /api -> ${target}`);

export default {
  '/api': {
    target,
    secure: false,
    changeOrigin: true,
  },
};
