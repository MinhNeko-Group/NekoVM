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

public enum TJPF {
    /**
     * RGB pixel format
     *
     * The red, green, and blue components in the image are stored in 3-sample
     * pixels in the order R, G, B from lowest to highest memory address within
     * each pixel.
     */
    TJPF_RGB,
    /**
     * BGR pixel format
     *
     * The red, green, and blue components in the image are stored in 3-sample
     * pixels in the order B, G, R from lowest to highest memory address within
     * each pixel.
     */
    TJPF_BGR,
    /**
     * RGBX pixel format
     *
     * The red, green, and blue components in the image are stored in 4-sample
     * pixels in the order R, G, B from lowest to highest memory address within
     * each pixel.  The X component is ignored when compressing/encoding and
     * undefined when decompressing/decoding.
     */
    TJPF_RGBX,
    /**
     * BGRX pixel format
     *
     * The red, green, and blue components in the image are stored in 4-sample
     * pixels in the order B, G, R from lowest to highest memory address within
     * each pixel.  The X component is ignored when compressing/encoding and
     * undefined when decompressing/decoding.
     */
    TJPF_BGRX,
    /**
     * XBGR pixel format
     *
     * The red, green, and blue components in the image are stored in 4-sample
     * pixels in the order R, G, B from highest to lowest memory address within
     * each pixel.  The X component is ignored when compressing/encoding and
     * undefined when decompressing/decoding.
     */
    TJPF_XBGR,
    /**
     * XRGB pixel format
     *
     * The red, green, and blue components in the image are stored in 4-sample
     * pixels in the order B, G, R from highest to lowest memory address within
     * each pixel.  The X component is ignored when compressing/encoding and
     * undefined when decompressing/decoding.
     */
    TJPF_XRGB,
    /**
     * Grayscale pixel format
     *
     * Each 1-sample pixel represents a luminance (brightness) level from 0 to
     * the maximum sample value (which is, for instance, 255 for 8-bit samples or
     * 4095 for 12-bit samples or 65535 for 16-bit samples.)
     */
    TJPF_GRAY,
    /**
     * RGBA pixel format
     *
     * This is the same as @ref TJPF_RGBX, except that when
     * decompressing/decoding, the X component is guaranteed to be equal to the
     * maximum sample value, which can be interpreted as an opaque alpha channel.
     */
    TJPF_RGBA,
    /**
     * BGRA pixel format
     *
     * This is the same as @ref TJPF_BGRX, except that when
     * decompressing/decoding, the X component is guaranteed to be equal to the
     * maximum sample value, which can be interpreted as an opaque alpha channel.
     */
    TJPF_BGRA,
    /**
     * ABGR pixel format
     *
     * This is the same as @ref TJPF_XBGR, except that when
     * decompressing/decoding, the X component is guaranteed to be equal to the
     * maximum sample value, which can be interpreted as an opaque alpha channel.
     */
    TJPF_ABGR,
    /**
     * ARGB pixel format
     *
     * This is the same as @ref TJPF_XRGB, except that when
     * decompressing/decoding, the X component is guaranteed to be equal to the
     * maximum sample value, which can be interpreted as an opaque alpha channel.
     */
    TJPF_ARGB,
    /**
     * CMYK pixel format
     *
     * Unlike RGB, which is an additive color model used primarily for display,
     * CMYK (Cyan/Magenta/Yellow/Key) is a subtractive color model used primarily
     * for printing.  In the CMYK color model, the value of each color component
     * typically corresponds to an amount of cyan, magenta, yellow, or black ink
     * that is applied to a white background.  In order to convert between CMYK
     * and RGB, it is necessary to use a color management system (CMS.)  A CMS
     * will attempt to map colors within the printer's gamut to perceptually
     * similar colors in the display's gamut and vice versa, but the mapping is
     * typically not 1:1 or reversible, nor can it be defined with a simple
     * formula.  Thus, such a conversion is out of scope for a codec library.
     * However, the TurboJPEG API allows for compressing packed-pixel CMYK images
     * into YCCK JPEG images (see #TJCS_YCCK) and decompressing YCCK JPEG images
     * into packed-pixel CMYK images.
     */
    TJPF_CMYK,
    /**
     * Unknown pixel format
     *
     * Currently this is only used by #tj3LoadImage8(), #tj3LoadImage12(), and
     * #tj3LoadImage16().
     */
    TJPF_UNKNOWN = -1
}
