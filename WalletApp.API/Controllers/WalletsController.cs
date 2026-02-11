using Microsoft.AspNetCore.Mvc;
using WalletApp.Infrastructure.Services;

namespace WalletApp.API.Controllers
{
    // Controller for managing wallet-related operations.
    // Provides endpoints for creating wallets, retrieving balances, and adjusting balances.
    // Handles errors and returns appropriate HTTP status codes.

    [ApiController]
    [Route("api/wallets")]
    [Produces("application/json")]
    public class WalletsController : ControllerBase
    {
        // Dependency injection of the wallet service and logger.
        private readonly IWalletService _walletService;
        private readonly ILogger<WalletsController> _logger;

        public WalletsController(
            IWalletService walletService,
            ILogger<WalletsController> logger)
        {
            _walletService = walletService ?? throw new ArgumentNullException(nameof(walletService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }
        
        /// <response code="201">Wallet created successfully</response>
        /// <response code="400">Invalid currency or request data</response>
        [HttpPost]
        [ProducesResponseType(typeof(WalletDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        // Creates a new wallet with the specified currency and initial balance.
        public async Task<IActionResult> CreateWallet(
            [FromBody] CreateWalletRequest request,
            CancellationToken cancellationToken)
        {
            try
            {
                // Validate request
                if (string.IsNullOrWhiteSpace(request.Currency))
                {
                    return BadRequest(new ErrorResponse
                    {
                        Error = "Currency is required",
                        StatusCode = 400
                    });
                }

                // Create the wallet using the wallet service
                var wallet = await _walletService.CreateWalletAsync(
                    request.Currency,
                    request.InitialBalance,
                    cancellationToken);

                // Map to DTO
                var walletDto = new WalletDto
                {
                    Id = wallet.Id,
                    Balance = wallet.Balance,
                    Currency = wallet.Currency,
                    CreatedAt = wallet.CreatedAt
                };

                // Return Created response with location header
                return CreatedAtAction(
                    nameof(GetWalletBalance),
                    new { walletId = wallet.Id },
                    walletDto);
            }
            // Handle specific exceptions and return appropriate error responses
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Invalid request to create wallet");
                return BadRequest(new ErrorResponse
                {
                    Error = ex.Message,
                    StatusCode = 400
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating wallet");
                return StatusCode(500, new ErrorResponse
                {
                    Error = "An error occurred while creating the wallet",
                    StatusCode = 500
                });
            }
        }

        /// <response code="200">Balance retrieved successfully</response>
        /// <response code="404">Wallet not found</response>
        /// <response code="400">Invalid currency code</response>
        [HttpGet("{walletId}")]
        [ProducesResponseType(typeof(WalletBalanceDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]

        // Retrieves the balance of the specified wallet, optionally converting to a different currency.
        public async Task<IActionResult> GetWalletBalance(
            [FromRoute] long walletId,
            [FromQuery] string? currency = null,
            CancellationToken cancellationToken = default)
        {
            try
            {
                // Get the wallet balance using the wallet service
                var balanceResponse = await _walletService.GetWalletBalanceAsync(
                    walletId,
                    currency,
                    cancellationToken);

                // Map to DTO
                var dto = new WalletBalanceDto
                {
                    WalletId = balanceResponse.WalletId,
                    Balance = balanceResponse.OriginalBalance,
                    Currency = balanceResponse.OriginalCurrency,
                    ConvertedBalance = balanceResponse.ConvertedBalance,
                    ConvertedCurrency = balanceResponse.ConvertedCurrency,
                    AsOfDate = balanceResponse.AsOfDate
                };

                return Ok(dto);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning("Wallet {WalletId} not found", walletId);
                return NotFound(new ErrorResponse
                {
                    Error = ex.Message,
                    StatusCode = 404
                });
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Currency conversion failed for wallet {WalletId}", walletId);
                return BadRequest(new ErrorResponse
                {
                    Error = ex.Message,
                    StatusCode = 400
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving wallet balance for {WalletId}", walletId);
                return StatusCode(500, new ErrorResponse
                {
                    Error = "An error occurred while retrieving the wallet balance",
                    StatusCode = 500
                });
            }
        }


        /// <response code="200">Balance adjusted successfully</response>
        /// <response code="404">Wallet not found</response>
        /// <response code="400">Invalid parameters or insufficient funds</response>
         
        // Adjusts the balance of the specified wallet based on the provided strategy.
        [HttpPost("{walletId}/adjustbalance")]
        [ProducesResponseType(typeof(AdjustBalanceResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> AdjustBalance(
            [FromRoute] long walletId,
            [FromQuery] decimal amount,
            [FromQuery] string currency,
            [FromQuery] string strategy,
            CancellationToken cancellationToken)
        {
            try
            {
                // Validate parameters
                if (amount <= 0)
                {
                    return BadRequest(new ErrorResponse
                    {
                        Error = "Amount must be positive",
                        StatusCode = 400
                    });
                }

                if (string.IsNullOrWhiteSpace(currency))
                {
                    return BadRequest(new ErrorResponse
                    {
                        Error = "Currency is required",
                        StatusCode = 400
                    });
                }

                if (string.IsNullOrWhiteSpace(strategy))
                {
                    return BadRequest(new ErrorResponse
                    {
                        Error = "Strategy is required. Valid values: AddFunds, SubtractFunds, ForceSubtractFunds",
                        StatusCode = 400
                    });
                }

                // Adjust the wallet balance using the wallet service
                await _walletService.AdjustWalletBalanceAsync(
                    walletId,
                    amount,
                    currency,
                    strategy,
                    cancellationToken);

                // Retrieve the updated balance
                var updatedBalance = await _walletService.GetWalletBalanceAsync(walletId, null, cancellationToken);

                return Ok(new AdjustBalanceResponse
                {
                    Success = true,
                    Message = $"Balance adjusted successfully using {strategy}",
                    NewBalance = updatedBalance.OriginalBalance,
                    Currency = updatedBalance.OriginalCurrency
                });
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning("Wallet {WalletId} not found for balance adjustment", walletId);
                return NotFound(new ErrorResponse
                {
                    Error = ex.Message,
                    StatusCode = 404
                });
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Invalid parameters for balance adjustment");
                return BadRequest(new ErrorResponse
                {
                    Error = ex.Message,
                    StatusCode = 400
                });
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Balance adjustment failed for wallet {WalletId}", walletId);
                return BadRequest(new ErrorResponse
                {
                    Error = ex.Message,
                    StatusCode = 400
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adjusting balance for wallet {WalletId}", walletId);
                return StatusCode(500, new ErrorResponse
                {
                    Error = "An error occurred while adjusting the wallet balance",
                    StatusCode = 500
                });
            }
        }
    }

    // Request model for creating a new wallet.
    public class CreateWalletRequest
    {
        public string Currency { get; set; } = string.Empty;
        public decimal InitialBalance { get; set; } = 0;
    }

    // Data transfer object for wallet information.
    public class WalletDto
    {
        public long Id { get; set; }
        public decimal Balance { get; set; }
        public string Currency { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    // Data transfer object for wallet balance information.
    public class WalletBalanceDto
    {
        public long WalletId { get; set; }
        public decimal Balance { get; set; }
        public string Currency { get; set; } = string.Empty;
        public decimal? ConvertedBalance { get; set; }
        public string? ConvertedCurrency { get; set; }
        public DateTime AsOfDate { get; set; }
    }

    // Response model for balance adjustment results.
    public class AdjustBalanceResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public decimal NewBalance { get; set; }
        public string Currency { get; set; } = string.Empty;
    }

    // Standardized error response model.
    public class ErrorResponse
    {
        public string Error { get; set; } = string.Empty;
        public int StatusCode { get; set; }
    }

}
