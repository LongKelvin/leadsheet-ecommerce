#!/bin/bash
# Fix Windows line endings in environment files for WSL compatibility

echo "🔧 Converting Windows line endings to Unix format..."

# Convert .env files
if [ -f "../.env.local" ]; then
    sed -i 's/\r$//' ../.env.local
    echo "✅ Fixed .env.local"
fi

if [ -f "../.env.docker" ]; then
    sed -i 's/\r$//' ../.env.docker
    echo "✅ Fixed .env.docker"
fi

if [ -f "../.env" ]; then
    sed -i 's/\r$//' ../.env
    echo "✅ Fixed .env"
fi

echo "✅ Line ending conversion complete!"
echo "💡 This fixes the '\$'\\r': command not found' errors in WSL"
