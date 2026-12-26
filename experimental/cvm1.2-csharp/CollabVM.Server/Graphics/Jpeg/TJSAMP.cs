/*
 * Copyright (C)2009-2015, 2017, 2020-2024 D. R. Commander.
 *                                         All Rights Reserved.
 *
 * Redistribution and use in source and binary forms, with or without
 * modification, are permitted provided that the following conditions are met:
 *
 * - Redistributions of source code must retain the above copyright notice,
 *   this list of conditions and the following disclaimer.
 * - Redistributions in binary form must reproduce the above copyright notice,
 *   this list of conditions and the following disclaimer in the documentation
 *   and/or other materials provided with the distribution.
 * - Neither the name of the libjpeg-turbo Project nor the names of its
 *   contributors may be used to endorse or promote products derived from this
 *   software without specific prior written permission.
 *
 * THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS "AS IS",
 * AND ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE
 * IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR PURPOSE
 * ARE DISCLAIMED.  IN NO EVENT SHALL THE COPYRIGHT HOLDERS OR CONTRIBUTORS BE
 * LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL, SPECIAL, EXEMPLARY, OR
 * CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT LIMITED TO, PROCUREMENT OF
 * SUBSTITUTE GOODS OR SERVICES; LOSS OF USE, DATA, OR PROFITS; OR BUSINESS
 * INTERRUPTION) HOWEVER CAUSED AND ON ANY THEORY OF LIABILITY, WHETHER IN
 * CONTRACT, STRICT LIABILITY, OR TORT (INCLUDING NEGLIGENCE OR OTHERWISE)
 * ARISING IN ANY WAY OUT OF THE USE OF THIS SOFTWARE, EVEN IF ADVISED OF THE
 * POSSIBILITY OF SUCH DAMAGE.
 */
namespace CollabVM.Server.Graphics.Jpeg;

public enum TJSAMP {
    /**
     * 4:4:4 chrominance subsampling (no chrominance subsampling)
     *
     * The JPEG or YUV image will contain one chrominance component for every
     * pixel in the source image.
     */
    TJSAMP_444,
    /**
     * 4:2:2 chrominance subsampling
     *
     * The JPEG or YUV image will contain one chrominance component for every 2x1
     * block of pixels in the source image.
     */
    TJSAMP_422,
    /**
     * 4:2:0 chrominance subsampling
     *
     * The JPEG or YUV image will contain one chrominance component for every 2x2
     * block of pixels in the source image.
     */
    TJSAMP_420,
    /**
     * Grayscale
     *
     * The JPEG or YUV image will contain no chrominance components.
     */
    TJSAMP_GRAY,
    /**
     * 4:4:0 chrominance subsampling
     *
     * The JPEG or YUV image will contain one chrominance component for every 1x2
     * block of pixels in the source image.
     *
     * @note 4:4:0 subsampling is not fully accelerated in libjpeg-turbo.
     */
    TJSAMP_440,
    /**
     * 4:1:1 chrominance subsampling
     *
     * The JPEG or YUV image will contain one chrominance component for every 4x1
     * block of pixels in the source image.  All else being equal, a JPEG image
     * with 4:1:1 subsampling is almost exactly the same size as a JPEG image
     * with 4:2:0 subsampling, and in the aggregate, both subsampling methods
     * produce approximately the same perceptual quality.  However, 4:1:1 is
     * better able to reproduce sharp horizontal features.
     *
     * @note 4:1:1 subsampling is not fully accelerated in libjpeg-turbo.
     */
    TJSAMP_411,
    /**
     * 4:4:1 chrominance subsampling
     *
     * The JPEG or YUV image will contain one chrominance component for every 1x4
     * block of pixels in the source image.  All else being equal, a JPEG image
     * with 4:4:1 subsampling is almost exactly the same size as a JPEG image
     * with 4:2:0 subsampling, and in the aggregate, both subsampling methods
     * produce approximately the same perceptual quality.  However, 4:4:1 is
     * better able to reproduce sharp vertical features.
     *
     * @note 4:4:1 subsampling is not fully accelerated in libjpeg-turbo.
     */
    TJSAMP_441,
    /**
     * Unknown subsampling
     *
     * The JPEG image uses an unusual type of chrominance subsampling.  Such
     * images can be decompressed into packed-pixel images, but they cannot be
     * - decompressed into planar YUV images,
     * - losslessly transformed if #TJXOPT_CROP is specified and #TJXOPT_GRAY is
     * not specified, or
     * - partially decompressed using a cropping region.
     */
    TJSAMP_UNKNOWN = -1
};
