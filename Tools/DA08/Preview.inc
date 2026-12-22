        /// <summary>The low fans need more space below the pedestal in the Heroes tab.</summary>
        public void ShowInHeroes(CharacterLook look)
        {
            Show(look);
            if (Body != null && look.Crescent != null && _camera != null)
            {
                _framingFans = true;
                FrameFans();
            }
        }

        private void FrameFans()
        {
            // Approved DA08 framing. Leave the authored lens, camera transform and model alone.
            var projection = Matrix4x4.Perspective(29.5f, _camera.aspect, _camera.nearClipPlane, _camera.farClipPlane);
            projection.m12 = -2f * 34f / 1024f;
            _camera.projectionMatrix = projection;
        }

        public void RestoreFraming()
        {
            if (_framingFans && _camera != null)
                _camera.ResetProjectionMatrix();
            _framingFans = false;
        }
