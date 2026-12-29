import { setTimeout as wait } from "node:timers/promises";
import type { Loader } from "astro/loaders";

/** How long to wait before each new attempt, in milliseconds. */
const RETRY_DELAYS = [2_000, 5_000, 10_000];

/** The GitHub Actions events whose site is never published: a pull request's is only a preview, the merge queue's goes nowhere. */
const UNPUBLISHED_EVENTS = ["pull_request", "merge_group"];

/**
 * Loads the changelog again when it fails: the loader reads GitHub's releases over the network, makes one attempt and has no option for
 * more. When every attempt fails, a build whose site is never published goes on without the releases; any other fails, so the published
 * site can't lose its changelog unnoticed.
 */
export function retryChangelogs<T extends Loader>(loader: T): T {
    return {
        ...loader,
        load: async context => {
            for (const delay of RETRY_DELAYS) {
                try {
                    return await loader.load(context);
                } catch (error) {
                    context.logger.warn(`Loading the changelog failed (${describe(error)}). Trying again in ${delay / 1_000} seconds.`);
                    await wait(delay);
                }
            }

            try {
                return await loader.load(context);
            } catch (error) {
                if (!UNPUBLISHED_EVENTS.includes(process.env.GITHUB_EVENT_NAME ?? "")) throw error;
                context.logger.warn(`Loading the changelog failed (${describe(error)}). This site is built without it, as it is never published.`);
            }
        },
    };
}

function describe(error: unknown): string {
    if (!(error instanceof Error)) return String(error);
    return error.cause instanceof Error ? `${error.message}: ${error.cause.message}` : error.message;
}
