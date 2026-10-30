// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1008:0000; signature and types are provisional.
// Calls: [USER::REGISTERCLASS, USER::LOADICON, GDI::GETSTOCKOBJECT]
// Callers: [FUN_1000_0000]

void __cdecl16far FUN_1008_0000(void)

{
  int iVar1;
  int unaff_BP;
  undefined2 unaff_CS;
  undefined2 uVar2;
  undefined2 local_1e;
  undefined2 local_1c;
  undefined2 local_1a;
  undefined2 local_18;
  undefined2 local_16;
  undefined2 local_14;
  undefined2 local_12;
  undefined2 local_10;
  undefined2 local_e;
  undefined2 local_c;
  undefined2 local_a;
  undefined2 local_8;
  undefined2 local_6;
  undefined2 uStack_4;
  int iStack_2;
  
                    /* Segment:    2
                       Offset:     00005a80
                       Length:     3632
                       Min Alloc:  3632
                       Flags:      1d50
                           Code
                           Discardable
                           Moveable
                           Preload
                           Impure (Non-shareable)
                        */
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  local_1e = 0xb;
  local_1c = 0x19c;
  local_1a = 0x1000;
  local_18 = 0;
  local_16 = 0;
  local_14 = DAT_10f8_3d28;
  uVar2 = DAT_10f8_3d28;
  local_12 = LOADICON(unaff_CS,1,0);
  local_10 = 0;
  local_e = GETSTOCKOBJECT(0x2cf0,0,uVar2);
  local_c = 0xb8;
  local_a = 0x10f8;
  local_8 = 0xb8;
  local_6 = 0x10f8;
  iVar1 = REGISTERCLASS(0x2cf0,&local_1e);
  if (iVar1 != 0) {
    local_1c = 0xb72;
    local_1a = 0x1000;
    local_a = 0;
    local_c = 0;
    local_8 = 0xd4;
    local_6 = 0x10f8;
    local_12 = 0;
    local_e = 0;
    iVar1 = REGISTERCLASS(0x2cf0,&local_1e);
    if (iVar1 != 0) {
      local_1c = 0x16f4;
      local_1a = 0x1000;
      local_a = 0;
      local_c = 0;
      local_8 = 0xdc;
      local_6 = 0x10f8;
      local_e = GETSTOCKOBJECT(0x2cf0,0);
      iVar1 = REGISTERCLASS(0x2cf0,&local_1e);
      if (iVar1 != 0) {
        local_1c = 0xfd0;
        local_1a = 0x1000;
        local_8 = 0xc0;
        local_6 = 0x10f8;
        iVar1 = REGISTERCLASS(0x2cf0,&local_1e);
        if (iVar1 != 0) {
          local_1c = 0x1788;
          local_1a = 0x1000;
          local_8 = 200;
          local_6 = 0x10f8;
          iVar1 = REGISTERCLASS(0x2cf0,&local_1e);
          if (iVar1 != 0) {
            local_1c = 0;
            local_1a = 0x1018;
            local_8 = 0xe2;
            local_6 = 0x10f8;
            iVar1 = REGISTERCLASS(0x2cf0,&local_1e);
            if (iVar1 != 0) {
              local_1c = 0;
              local_1a = 0x1020;
              local_8 = 0xec;
              local_6 = 0x10f8;
              local_a = 0;
              local_c = 0;
              local_16 = 8;
              iVar1 = REGISTERCLASS(0x2cf0,&local_1e);
              if (iVar1 != 0) {
                local_1c = 0x197a;
                local_1a = 0x1000;
                local_8 = 0xfc;
                local_6 = 0x10f8;
                local_16 = 0;
                iVar1 = REGISTERCLASS(0x2cf0,&local_1e);
                if (iVar1 != 0) {
                  local_1c = 0x12ec;
                  local_1a = 0x1030;
                  local_8 = 0x10a;
                  local_6 = 0x10f8;
                  local_16 = 6;
                  iVar1 = REGISTERCLASS(0x2cf0,&local_1e);
                  if (iVar1 != 0) {
                    local_1c = 0xe0c;
                    local_1a = 0x1008;
                    local_8 = 0x102;
                    local_6 = 0x10f8;
                    local_16 = 0;
                    local_e = GETSTOCKOBJECT(0x2cf0,4);
                    iVar1 = REGISTERCLASS(0x2cf0,&local_1e);
                    if (iVar1 != 0) {
                      local_1c = 0x1c4a;
                      local_1a = 0x1088;
                      local_8 = 0x112;
                      local_6 = 0x10f8;
                      local_16 = 4;
                      local_e = GETSTOCKOBJECT(0x2cf0,0);
                      iVar1 = REGISTERCLASS(0x2cf0,&local_1e);
                      if (iVar1 != 0) {
                        local_1c = 0x2a74;
                        local_1a = 0x1008;
                        local_8 = 0x11c;
                        local_6 = 0x10f8;
                        local_16 = 0;
                        local_e = GETSTOCKOBJECT(0x2cf0,0);
                        iVar1 = REGISTERCLASS(0x2cf0,&local_1e);
                        if (iVar1 != 0) {
                          local_1c = 0x1264;
                          local_1a = 0x1000;
                          local_8 = 0xf4;
                          local_6 = 0x10f8;
                          local_e = GETSTOCKOBJECT(0x2cf0,1);
                          REGISTERCLASS(0x2cf0,&local_1e);
                        }
                      }
                    }
                  }
                }
              }
            }
          }
        }
      }
    }
  }
  return;
}


