window.blazorPurityPaddle = (function () {
    let initialized = false;

    function initialize(token, environment) {
        if (initialized) {
            return;
        }

        if (!window.Paddle) {
            throw new Error("Paddle.js could not be loaded.");
        }

        if (!token) {
            throw new Error("Paddle client-side token is missing.");
        }

        if (environment.toLowerCase() === "sandbox") {
            Paddle.Environment.set("sandbox");
        }

        Paddle.Initialize({
            token: token,

            eventCallback: function (event) {
                if (event.name === "checkout.completed") {
                    window.location.href = "/billing/success";
                }
            }
        });

        initialized = true;
    }

    async function openCheckout(planCode, billingInterval) {
        if (!initialized) {
            throw new Error("Paddle has not been initialized.");
        }

        const response = await fetch("/api/billing/checkout", {
            method: "POST",
            credentials: "same-origin",
            headers: {
                "Content-Type": "application/json"
            },
            body: JSON.stringify({
                planCode: planCode,
                billingInterval: billingInterval
            })
        });

        let result;

        try {
            result = await response.json();
        } catch {
            throw new Error("Unable to read the checkout response.");
        }

        if (!response.ok) {
            throw new Error(
                result.message || "Unable to create checkout."
            );
        }

        if (!result.transactionId) {
            throw new Error("Transaction ID was not returned.");
        }

        Paddle.Checkout.open({
            transactionId: result.transactionId,

            settings: {
                displayMode: "overlay",
                theme: "light",
                locale: "en"
            }
        });
    }

    return {
        initialize: initialize,
        openCheckout: openCheckout
    };
})();