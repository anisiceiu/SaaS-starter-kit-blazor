
window.blazorPurityPaddle = (() => {
    let initialized = false;
    let initializationPromise = null;

    async function waitForPaddle() {
        for (let i = 0; i < 100; i++) {
            if (window.Paddle &&
                typeof window.Paddle.Initialize === "function") {
                return;
            }

            await new Promise(resolve => setTimeout(resolve, 100));
        }

        throw new Error("Paddle.js SDK failed to load.");
    }

    async function initialize(clientToken, environment) {
        if (initialized) return;

        if (initializationPromise) {
            return initializationPromise;
        }

        initializationPromise = (async () => {
            await waitForPaddle();

            if (!clientToken) {
                throw new Error("Paddle client-side token is missing.");
            }

            if (environment?.toLowerCase() === "sandbox") {
                window.Paddle.Environment.set("sandbox");
            }

            window.Paddle.Initialize({
                token: clientToken
            });

            initialized = true;

            console.log("Paddle initialized successfully.");
        })();

        try {
            await initializationPromise;
        } catch (error) {
            initializationPromise = null;
            throw error;
        }
    }

    function openCheckout(transactionId) {
        if (!initialized) {
            throw new Error("Paddle has not been initialized.");
        }

        window.Paddle.Checkout.open({
            transactionId: transactionId
        });
    }

    return {
        initialize,
        openCheckout
    };
})();
