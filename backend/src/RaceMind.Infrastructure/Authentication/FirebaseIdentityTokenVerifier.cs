using FirebaseAdmin;
using FirebaseAdmin.Auth;
using Google.Apis.Auth.OAuth2;
using RaceMind.Application.Abstractions.Authentication;

namespace RaceMind.Infrastructure.Authentication;

public sealed class FirebaseIdentityTokenVerifier : IIdentityTokenVerifier
{
    private readonly string? _projectId;
    private readonly object _sync = new();
    private FirebaseAuth? _firebaseAuth;

    public FirebaseIdentityTokenVerifier(string? projectId)
    {
        _projectId = projectId;
    }

    public async Task<VerifiedIdentity> VerifyAsync(string idToken, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        FirebaseToken token = await GetFirebaseAuth().VerifyIdTokenAsync(idToken, checkRevoked: true);
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(token.Uid))
        {
            throw new InvalidOperationException("The Firebase token has no UID.");
        }

        return new VerifiedIdentity(token.Uid);
    }

    private FirebaseAuth GetFirebaseAuth()
    {
        if (_firebaseAuth is not null)
        {
            return _firebaseAuth;
        }

        lock (_sync)
        {
            if (_firebaseAuth is not null)
            {
                return _firebaseAuth;
            }

            if (string.IsNullOrWhiteSpace(_projectId))
            {
                throw new InvalidOperationException("Firebase:ProjectId is required for ID token verification.");
            }

            FirebaseApp app = FirebaseApp.Create(new AppOptions
            {
                ProjectId = _projectId,
                Credential = GoogleCredential.GetApplicationDefault()
            });
            _firebaseAuth = FirebaseAuth.GetAuth(app);
            return _firebaseAuth;
        }
    }
}
