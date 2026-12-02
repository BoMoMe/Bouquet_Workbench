import { dotnet } from './mg-runtime/_framework/dotnet.js';

const runtime = dotnet.create().then(async ({ getAssemblyExports, getConfig }) =>
  getAssemblyExports(getConfig().mainAssemblyName));

self.onmessage = async ({ data }) => {
  try {
    const { Program } = await runtime;
    self.postMessage(JSON.parse(Program.Generate(JSON.stringify(data))));
  } catch (error) {
    self.postMessage({ error: error.message });
  }
};
